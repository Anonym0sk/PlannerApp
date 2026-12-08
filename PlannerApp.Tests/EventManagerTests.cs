using System;
using System.Collections.Generic;
using PlannerApp;
using PlannerApp.Tests.Fakes;
using Xunit;

namespace PlannerApp.Tests
{
    public class EventManagerTests
    {
        private readonly DateTime _baseDate = new DateTime(2026, 11, 2, 10, 0, 0);
        private readonly FakeEventStorage _storage;
        private readonly EventManager _manager;

        public EventManagerTests()
        {
            _storage = new FakeEventStorage();
            _manager = new EventManager(_storage);
        }

        // ==========================================
        // 1. ADD EVENT, VALIDATION & ID GENERATION
        // ==========================================

        [Fact]
        public void AddEvent_FirstEvent_AssignsIdAndAddsToList()
        {
            Event newEvent = new Event
            {
                Name = "Meeting",
                Category = "Work",
                Description = "Sprint planning",
                Notes = "Bring laptop",
                Start = _baseDate,
                End = _baseDate.AddHours(1),
                IsAllDay = false
            };

            bool result = _manager.AddEvent(newEvent);
            List<Event> all = _manager.GetAllEvents();

            Assert.True(result);
            Assert.Single(all);
            Assert.NotEqual(Guid.Empty, all[0].Id);
            Assert.Equal("Meeting", all[0].Name);
            Assert.Equal("Work", all[0].Category);
            Assert.Equal("Sprint planning", all[0].Description);
            Assert.Equal("Bring laptop", all[0].Notes);
        }

        [Fact]
        public void AddEvent_MultipleEvents_AssignsUniqueSequentialIds()
        {
            Event e1 = new Event {Name = "E1", Start = _baseDate, End = _baseDate.AddHours(1)};
            Event e2 = new Event {Name = "E2", Start = _baseDate.AddHours(2), End = _baseDate.AddHours(3)};

            _manager.AddEvent(e1);
            _manager.AddEvent(e2);

            Assert.NotEqual(e1.Id, e2.Id);
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        [Fact]
        public void AddEvent_AfterDeletingEvent_StillAssignsUniqueId()
        {
            Event e1 = new Event {Name = "E1", Start = _baseDate, End = _baseDate.AddHours(1)};
            Event e2 = new Event {Name = "E2", Start = _baseDate.AddHours(2), End = _baseDate.AddHours(3)};

            _manager.AddEvent(e1);
            _manager.AddEvent(e2);
            _manager.DeleteEvent(e1.Id);

            Event e3 = new Event {Name = "E3", Start = _baseDate.AddHours(4), End = _baseDate.AddHours(5)};
            _manager.AddEvent(e3);

            Assert.NotEqual(e2.Id, e3.Id);
        }

        [Fact]
        public void AddEvent_NullEvent_ReturnsFalse()
        {
            Assert.False(_manager.AddEvent(null!));
        }

        [Fact]
        public void AddEvent_EndBeforeStartOnTimedEvent_ReturnsFalse()
        {
            Event invalidEvent = new Event
            {
                Name = "Time Paradox",
                Start = _baseDate.AddHours(2),
                End = _baseDate, // End is earlier than Start
                IsAllDay = false
            };

            Assert.False(_manager.AddEvent(invalidEvent));
            Assert.Empty(_manager.GetAllEvents());
        }

        [Fact]
        public void AddEvent_ZeroDurationEvent_ReturnsTrueAndDoesNotConflict()
        {
            Event zeroDuration = new Event
            {
                Name = "Reminder",
                Start = _baseDate,
                End = _baseDate // Start == End
            };

            Event secondZeroDuration = new Event
            {
                Name = "Second Reminder",
                Start = _baseDate,
                End = _baseDate
            };

            Assert.True(_manager.AddEvent(zeroDuration));
            Assert.True(_manager.AddEvent(secondZeroDuration));
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        // ==========================================
        // 2. CONFLICT DETECTION TESTS
        // ==========================================

        // Existing event is always scheduled from 10:00 to 12:00
        [Theory]
        [InlineData(10, 0, 12, 0)]  // Exact same time slot
        [InlineData(9, 30, 10, 30)] // Overlaps start (from the left)
        [InlineData(11, 30, 12, 30)]// Overlaps end (from the right)
        [InlineData(10, 30, 11, 30)]// New event is completely inside existing event
        [InlineData(9, 0, 13, 0)]   // New event completely surrounds existing event
        [InlineData(10, 0, 10, 15)] // Same start time, shorter duration
        [InlineData(11, 45, 12, 0)] // Same end time, shorter duration
        public void AddEvent_OverlappingTimeSlots_ReturnsFalse(int startHour, int startMin, int endHour, int endMin)
        {
            _manager.AddEvent(new Event
            {
                Name = "Existing",
                Start = new DateTime(2026, 11, 2, 10, 0, 0),
                End = new DateTime(2026, 11, 2, 12, 0, 0)
            });

            Event candidate = new Event
            {
                Name = "Conflicting",
                Start = new DateTime(2026, 11, 2, startHour, startMin, 0),
                End = new DateTime(2026, 11, 2, endHour, endMin, 0)
            };

            bool result = _manager.AddEvent(candidate);

            Assert.False(result);
            Assert.Single(_manager.GetAllEvents());
        }

        [Theory]
        [InlineData(8, 0, 10, 0)]   // Ends exactly when existing starts (seamless before)
        [InlineData(12, 0, 14, 0)]  // Starts exactly when existing ends (seamless after)
        [InlineData(7, 0, 8, 0)]    // Completely before
        [InlineData(15, 0, 16, 0)]  // Completely after
        public void AddEvent_NonOverlappingAndBoundaryTimeSlots_ReturnsTrue(int startHour, int startMin, int endHour, int endMin)
        {
            _manager.AddEvent(new Event
            {
                Name = "Existing",
                Start = new DateTime(2026, 11, 2, 10, 0, 0),
                End = new DateTime(2026, 11, 2, 12, 0, 0)
            });

            Event candidate = new Event
            {
                Name = "Valid",
                Start = new DateTime(2026, 11, 2, startHour, startMin, 0),
                End = new DateTime(2026, 11, 2, endHour, endMin, 0)
            };

            bool result = _manager.AddEvent(candidate);

            Assert.True(result);
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        [Fact]
        public void AddEvent_NewEventIsAllDay_IgnoresConflictWithTimedEvent()
        {
            _manager.AddEvent(new Event
            {
                Start = _baseDate,
                End = _baseDate.AddHours(2),
                IsAllDay = false
            });

            Event allDay = new Event
            {
                Start = _baseDate.Date,
                End = _baseDate.Date.AddDays(1),
                IsAllDay = true
            };

            Assert.True(_manager.AddEvent(allDay));
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        [Fact]
        public void AddEvent_ExistingEventIsAllDay_DoesNotBlockNewTimedEvent()
        {
            _manager.AddEvent(new Event
            {
                Start = _baseDate.Date,
                End = _baseDate.Date.AddDays(1),
                IsAllDay = true
            });

            Event timed = new Event
            {
                Start = _baseDate,
                End = _baseDate.AddHours(2),
                IsAllDay = false
            };

            Assert.True(_manager.AddEvent(timed));
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        [Fact]
        public void AddEvent_NewEventHasNullEnd_IgnoresConflict()
        {
            _manager.AddEvent(new Event
            {
                Start = _baseDate,
                End = _baseDate.AddHours(2)
            });

            Event openEnded = new Event
            {
                Start = _baseDate.AddMinutes(30),
                End = null
            };

            Assert.True(_manager.AddEvent(openEnded));
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        [Fact]
        public void AddEvent_ExistingEventHasNullEnd_DoesNotBlockNewEvent()
        {
            _manager.AddEvent(new Event
            {
                Start = _baseDate,
                End = null
            });

            Event timed = new Event
            {
                Start = _baseDate.AddMinutes(30),
                End = _baseDate.AddHours(1)
            };

            Assert.True(_manager.AddEvent(timed));
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        [Fact]
        public void HasConflict_NullEvent_ReturnsFalse()
        {
            Assert.False(_manager.HasConflict(null!));
        }

        // ==========================================
        // 3. READ, SEARCH & STATE INTEGRITY TESTS
        // ==========================================

        [Fact]
        public void GetAllEvents_EmptyManager_ReturnsEmptyList()
        {
            List<Event> result = _manager.GetAllEvents();

            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public void GetAllEvents_ModifyingReturnedList_DoesNotAffectInternalState()
        {
            _manager.AddEvent(new Event {Name = "Protected Event"});

            List<Event> externalList = _manager.GetAllEvents();
            externalList.Clear();

            Assert.Single(_manager.GetAllEvents());
        }

        [Fact]
        public void GetEventById_ExistingId_ReturnsCorrectEvent()
        {
            Event ev = new Event {Name = "Target"};
            _manager.AddEvent(ev);

            Event? found = _manager.GetEventById(ev.Id);

            Assert.NotNull(found);
            Assert.Equal("Target", found.Name);
        }

        [Fact]
        public void GetEventById_InvalidId_ReturnsNull()
        {
            Guid invalidId = Guid.Empty;
            _manager.AddEvent(new Event {Name = "Existing"});

            Assert.Null(_manager.GetEventById(invalidId));
        }

        [Fact]
        public void GetEventById_NonExistingId_ReturnsNull()
        {
            Guid invalidId = Guid.NewGuid();
            _manager.AddEvent(new Event {Name = "Existing"});

            Assert.Null(_manager.GetEventById(invalidId));
        }

        [Fact]
        public void GetEventsByName_PartialAndCaseInsensitive_ReturnsMatches()
        {
            _manager.AddEvent(new Event {Name = "Annual Dentist Checkup"});
            _manager.AddEvent(new Event {Name = "Team Meeting"});
            _manager.AddEvent(new Event {Name = null!}); // Edge case: null Name must not throw NullReferenceException

            List<Event> results = _manager.GetEventsByName("dentist");

            Assert.Single(results);
            Assert.Equal("Annual Dentist Checkup", results[0].Name);
        }

        [Fact]
        public void GetEventsByName_NoMatch_ReturnsEmptyList()
        {
            _manager.AddEvent(new Event {Name = "Team Meeting"});

            List<Event> results = _manager.GetEventsByName("Vacation");

            Assert.Empty(results);
        }

        [Fact]
        public void GetEventsByCategory_PartialAndCaseInsensitive_ReturnsMatches()
        {
            _manager.AddEvent(new Event {Name = "E1", Category = "Health & Medical"});
            _manager.AddEvent(new Event {Name = "E2", Category = "Work"});
            _manager.AddEvent(new Event {Name = "E3", Category = null!}); // Edge case: null Category must not throw NullReferenceException

            List<Event> results = _manager.GetEventsByCategory("MEDICAL");

            Assert.Single(results);
            Assert.Equal("E1", results[0].Name);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void SearchMethods_NullOrWhitespaceQuery_ReturnsEmptyList(string? query)
        {
            _manager.AddEvent(new Event {Name = "Meeting", Category = "Work"});

            Assert.Empty(_manager.GetEventsByName(query!));
            Assert.Empty(_manager.GetEventsByCategory(query!));
        }

        [Fact]
        public void GetEventsByDate_MatchesRegardlessOfTimeOfDay()
        {
            _manager.AddEvent(new Event {Name = "Early", Start = new DateTime(2026, 11, 2, 0, 1, 0)});
            _manager.AddEvent(new Event {Name = "Late", Start = new DateTime(2026, 11, 2, 23, 59, 0)});
            _manager.AddEvent(new Event {Name = "NextDay", Start = new DateTime(2026, 11, 3, 0, 0, 0)});

            List<Event> results = _manager.GetEventsByDate(new DateTime(2026, 11, 2, 15, 30, 0));

            Assert.Equal(2, results.Count);
        }

        [Fact]
        public void GetEventsByDate_MultiDayEvent_MatchesMiddleDay()
        {
            _manager.AddEvent(new Event
            {
                Name = "3-Day Conference",
                Start = new DateTime(2026, 11, 1, 9, 0, 0),
                End = new DateTime(2026, 11, 3, 17, 0, 0)
            });

            List<Event> middleDayResults = _manager.GetEventsByDate(new DateTime(2026, 11, 2));

            Assert.Single(middleDayResults);
            Assert.Equal("3-Day Conference", middleDayResults[0].Name);
        }

        [Fact]
        public void GetEventsbyRange_IncludesBoundariesAndExcludesOutside()
        {
            DateTime rangeStart = new DateTime(2026, 11, 10, 0, 0, 0);
            DateTime rangeEnd = new DateTime(2026, 11, 20, 23, 59, 59);

            _manager.AddEvent(new Event {Name = "Before", Start = rangeStart.AddSeconds(-1)});
            _manager.AddEvent(new Event {Name = "OnStart", Start = rangeStart});
            _manager.AddEvent(new Event {Name = "Inside", Start = new DateTime(2026, 11, 15)});
            _manager.AddEvent(new Event {Name = "OnEnd", Start = rangeEnd});
            _manager.AddEvent(new Event {Name = "After", Start = rangeEnd.AddSeconds(1)});

            List<Event> results = _manager.GetEventsbyRange(rangeStart, rangeEnd);

            Assert.Equal(3, results.Count);
            Assert.Contains(results, e => e.Name == "OnStart");
            Assert.Contains(results, e => e.Name == "Inside");
            Assert.Contains(results, e => e.Name == "OnEnd");
        }

        [Fact]
        public void GetEventsbyRange_StartAfterEnd_ReturnsEmptyList()
        {
            _manager.AddEvent(new Event {Name = "Event", Start = _baseDate});

            List<Event> results = _manager.GetEventsbyRange(_baseDate.AddDays(5), _baseDate.AddDays(-5));

            Assert.Empty(results);
        }

        // ==========================================
        // 4. UPDATE EVENT TESTS
        // ==========================================

        [Fact]
        public void UpdateEvent_ValidChangesAndSameTime_UpdatesAllPropertiesAndReturnsTrue()
        {
            Event original = new Event
            {
                Name = "Old Name",
                Category = "Old Cat",
                Description = "Old Desc",
                Notes = "Old Notes",
                Start = _baseDate,
                End = _baseDate.AddHours(1),
                IsAllDay = false
            };
            _manager.AddEvent(original);

            Event updated = new Event
            {
                Id = original.Id,
                Name = "New Name",
                Category = "New Cat",
                Description = "New Desc",
                Notes = "New Notes",
                Start = _baseDate,
                End = _baseDate.AddHours(1),
                IsAllDay = true
            };

            bool result = _manager.UpdateEvent(updated);
            Event? saved = _manager.GetEventById(original.Id);

            Assert.True(result);
            Assert.NotNull(saved);
            Assert.Equal("New Name", saved.Name);
            Assert.Equal("New Cat", saved.Category);
            Assert.Equal("New Desc", saved.Description);
            Assert.Equal("New Notes", saved.Notes);
            Assert.True(saved.IsAllDay);
        }

        [Fact]
        public void UpdateEvent_MovedToNewFreeSlot_FreesOldSlotForNewEvents()
        {
            Event e1 = new Event
            {
                Name = "Movable",
                Start = new DateTime(2026, 11, 2, 10, 0, 0),
                End = new DateTime(2026, 11, 2, 11, 0, 0)
            };
            _manager.AddEvent(e1);

            // Move e1 from 10:00-11:00 to 14:00-15:00
            Event moved = new Event
            {
                Id = e1.Id,
                Name = "Movable",
                Start = new DateTime(2026, 11, 2, 14, 0, 0),
                End = new DateTime(2026, 11, 2, 15, 0, 0)
            };
            Assert.True(_manager.UpdateEvent(moved));

            // Original 10:00-11:00 slot must now be available
            Event replacement = new Event
            {
                Name = "Replacement",
                Start = new DateTime(2026, 11, 2, 10, 0, 0),
                End = new DateTime(2026, 11, 2, 11, 0, 0)
            };
            Assert.True(_manager.AddEvent(replacement));
        }

        [Fact]
        public void UpdateEvent_MovedToConflictingSlot_ReturnsFalseAndPreservesOriginalData()
        {
            Event event1 = new Event
            {
                Name = "Event 1",
                Start = new DateTime(2026, 11, 2, 10, 0, 0),
                End = new DateTime(2026, 11, 2, 11, 0, 0)
            };
            Event event2 = new Event
            {
                Name = "Event 2",
                Start = new DateTime(2026, 11, 2, 12, 0, 0),
                End = new DateTime(2026, 11, 2, 13, 0, 0)
            };
            _manager.AddEvent(event1);
            _manager.AddEvent(event2);

            Event conflictingUpdate = new Event
            {
                Id = event2.Id,
                Name = "Changed Name That Should Not Save",
                Start = new DateTime(2026, 11, 2, 10, 30, 0), // Conflicts with event1
                End = new DateTime(2026, 11, 2, 11, 30, 0)
            };

            bool result = _manager.UpdateEvent(conflictingUpdate);
            Event? event2AfterFailedUpdate = _manager.GetEventById(event2.Id);

            Assert.False(result);
            Assert.Equal("Event 2", event2AfterFailedUpdate?.Name);
            Assert.Equal(new DateTime(2026, 11, 2, 12, 0, 0), event2AfterFailedUpdate?.Start);
        }

        [Fact]
        public void UpdateEvent_EndBeforeStart_ReturnsFalseAndPreservesOriginal()
        {
            Event original = new Event
            {
                Name = "Valid Event",
                Start = _baseDate,
                End = _baseDate.AddHours(1)
            };
            _manager.AddEvent(original);

            Event invalidUpdate = new Event
            {
                Id = original.Id,
                Name = "Corrupted",
                Start = _baseDate.AddHours(3),
                End = _baseDate.AddHours(1) // Invalid range
            };

            Assert.False(_manager.UpdateEvent(invalidUpdate));
            Assert.Equal("Valid Event", _manager.GetEventById(original.Id)?.Name);
        }

        [Fact]
        public void UpdateEvent_NullEvent_ReturnsFalse()
        {
            Assert.False(_manager.UpdateEvent(null!));
        }

        [Fact]
        public void UpdateEvent_NonExistingId_ReturnsFalse()
        {
            Event nonExisting = new Event {Name = "Ghost"};

            Assert.False(_manager.UpdateEvent(nonExisting));
        }

        // ==========================================
        // 5. DELETE EVENT TESTS
        // ==========================================

        [Fact]
        public void DeleteEvent_ExistingId_RemovesOnlyTargetEventAndReturnsTrue()
        {
            Event e1 = new Event {Name = "Keep", Start = _baseDate, End = _baseDate.AddHours(1)};
            Event e2 = new Event {Name = "Delete", Start = _baseDate.AddHours(2), End = _baseDate.AddHours(3)};
            _manager.AddEvent(e1);
            _manager.AddEvent(e2);

            bool result = _manager.DeleteEvent(e2.Id);

            Assert.True(result);
            Assert.Single(_manager.GetAllEvents());
            Assert.Null(_manager.GetEventById(e2.Id));
            Assert.NotNull(_manager.GetEventById(e1.Id));
        }

        [Fact]
        public void DeleteEvent_SameIdTwice_SecondCallReturnsFalse()
        {
            Event e1 = new Event {Name = "Once"};
            _manager.AddEvent(e1);

            Assert.True(_manager.DeleteEvent(e1.Id));
            Assert.False(_manager.DeleteEvent(e1.Id));
        }

        [Fact]
        public void DeleteEvent_InvalidId_ReturnsFalse()
        {
            Guid invalidId = Guid.Empty;
            _manager.AddEvent(new Event {Name = "Existing"});

            Assert.False(_manager.DeleteEvent(invalidId));
        }

        [Fact]
        public void DeleteEvent_NonExistingId_ReturnsFalse()
        {
            Guid invalidId = Guid.NewGuid();
            _manager.AddEvent(new Event {Name = "Existing"});

            Assert.False(_manager.DeleteEvent(invalidId));
        }

        // ==========================================
        // 6. PERSISTENCE INTEGRATION TESTS
        // ==========================================

        [Fact]
        public void Constructor_NullStorage_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new EventManager(null!));
        }

        [Fact]
        public void Constructor_LoadsExistingEventsFromStorage()
        {
            List<Event> initialEvents = new List<Event>
            {
                new Event {Name = "Persisted 1", Start = _baseDate, End = _baseDate.AddHours(1)},
                new Event {Name = "Persisted 2", Start = _baseDate.AddHours(2), End = _baseDate.AddHours(3)}
            };
            FakeEventStorage preloadedStorage = new FakeEventStorage(initialEvents);

            EventManager managerWithData = new EventManager(preloadedStorage);
            List<Event> loaded = managerWithData.GetAllEvents();

            Assert.Equal(2, loaded.Count);
            Assert.Equal("Persisted 1", loaded[0].Name);
            Assert.Equal("Persisted 2", loaded[1].Name);
            Assert.Equal(0, preloadedStorage.SaveAllCount);
        }

        [Fact]
        public void Constructor_LoadedEvents_PreserveIdsAndPreventDuplicateIdsOnNewAdd()
        {
            Guid existingId = Guid.NewGuid();

            List<Event> initialEvents = new List<Event>
            {
                new Event {Id = existingId, Name = "Existing", Start = _baseDate, End = _baseDate.AddHours(1)}
            };
            FakeEventStorage preloadedStorage = new FakeEventStorage(initialEvents);
            EventManager managerWithData = new EventManager(preloadedStorage);

            Event newEvent = new Event {Name = "New Event", Start = _baseDate.AddHours(2), End = _baseDate.AddHours(3) };
            managerWithData.AddEvent(newEvent);

            Assert.Equal(2, managerWithData.GetAllEvents().Count);
            Assert.NotNull(managerWithData.GetEventById(existingId));
            Assert.NotEqual(existingId, newEvent.Id);
            Assert.Equal(1, preloadedStorage.SaveAllCount);
        }

        [Fact]
        public void AddEvent_ValidEvent_PersistsAllPropertiesToStorage()
        {
            Event ev = new Event
            {
                Name = "Saved Event",
                Category = "Work",
                Description = "Desc",
                Notes = "Notes",
                Start = _baseDate,
                End = _baseDate.AddHours(1),
                IsAllDay = false
            };

            _manager.AddEvent(ev);

            List<Event> stored = _storage.LoadAll();
            Assert.Equal(1, _storage.SaveAllCount);
            Assert.Single(stored);
            Assert.Equal(ev.Id, stored[0].Id);
            Assert.Equal("Saved Event", stored[0].Name);
            Assert.Equal("Work", stored[0].Category);
            Assert.Equal("Desc", stored[0].Description);
            Assert.Equal("Notes", stored[0].Notes);
            Assert.Equal(_baseDate, stored[0].Start);
            Assert.Equal(_baseDate.AddHours(1), stored[0].End);
        }

        [Fact]
        public void AddEvent_NullEvent_DoesNotCallSaveAll()
        {
            _manager.AddEvent(null!);

            Assert.Equal(0, _storage.SaveAllCount);
            Assert.Empty(_storage.LoadAll());
        }

        [Fact]
        public void AddEvent_InvalidTimeRange_DoesNotCallSaveAll()
        {
            Event invalid = new Event
            {
                Name = "Invalid",
                Start = _baseDate.AddHours(2),
                End = _baseDate
            };

            _manager.AddEvent(invalid);

            Assert.Equal(0, _storage.SaveAllCount);
            Assert.Empty(_storage.LoadAll());
        }

        [Fact]
        public void AddEvent_ConflictingEvent_DoesNotCallSaveAll()
        {
            _manager.AddEvent(new Event {Name = "First", Start = _baseDate, End = _baseDate.AddHours(2)});
            Event conflicting = new Event {Name = "Conflict", Start = _baseDate.AddHours(1), End = _baseDate.AddHours(3)};

            bool result = _manager.AddEvent(conflicting);

            Assert.False(result);
            Assert.Equal(1, _storage.SaveAllCount);
            Assert.Single(_storage.LoadAll());
        }

        [Fact]
        public void UpdateEvent_ValidEvent_PersistsAllUpdatedPropertiesToStorage()
        {
            Event ev = new Event
            {
                Name = "Before",
                Category = "OldCat",
                Start = _baseDate,
                End = _baseDate.AddHours(1)
            };
            _manager.AddEvent(ev);

            Event updated = new Event
            {
                Id = ev.Id,
                Name = "After",
                Category = "NewCat",
                Description = "Updated Desc",
                Notes = "Updated Notes",
                Start = _baseDate.AddHours(3),
                End = _baseDate.AddHours(4),
                IsAllDay = true
            };
            bool result = _manager.UpdateEvent(updated);

            List<Event> stored = _storage.LoadAll();
            Assert.True(result);
            Assert.Equal(2, _storage.SaveAllCount);
            Assert.Single(stored);
            Assert.Equal("After", stored[0].Name);
            Assert.Equal("NewCat", stored[0].Category);
            Assert.Equal("Updated Desc", stored[0].Description);
            Assert.Equal("Updated Notes", stored[0].Notes);
            Assert.Equal(_baseDate.AddHours(3), stored[0].Start);
            Assert.Equal(_baseDate.AddHours(4), stored[0].End);
            Assert.True(stored[0].IsAllDay);
        }

        [Fact]
        public void UpdateEvent_NonExistingId_DoesNotCallSaveAll()
        {
            _manager.AddEvent(new Event {Name = "Existing", Start = _baseDate, End = _baseDate.AddHours(1)});
            Event ghost = new Event {Id = Guid.NewGuid(), Name = "Ghost", Start = _baseDate.AddHours(2), End = _baseDate.AddHours(3)};

            bool result = _manager.UpdateEvent(ghost);

            Assert.False(result);
            Assert.Equal(1, _storage.SaveAllCount);
        }

        [Fact]
        public void UpdateEvent_ConflictingSlot_DoesNotCallSaveAllAndPreservesStoredData()
        {
            Event e1 = new Event {Name = "E1", Start = _baseDate, End = _baseDate.AddHours(1)};
            Event e2 = new Event {Name = "E2", Start = _baseDate.AddHours(2), End = _baseDate.AddHours(3)};
            _manager.AddEvent(e1);
            _manager.AddEvent(e2);

            Event conflictingUpdate = new Event
            {
                Id = e2.Id,
                Name = "Should Not Persist",
                Start = _baseDate,
                End = _baseDate.AddHours(1)
            };

            bool result = _manager.UpdateEvent(conflictingUpdate);

            Assert.False(result);
            Assert.Equal(2, _storage.SaveAllCount);
            Assert.Equal("E2", _storage.LoadAll().Find(e => e.Id == e2.Id)?.Name);
        }

        [Fact]
        public void DeleteEvent_ExistingEvent_PersistsDeletionToStorage()
        {
            Event e1 = new Event {Name = "Keep", Start = _baseDate, End = _baseDate.AddHours(1)};
            Event e2 = new Event {Name = "To Delete", Start = _baseDate.AddHours(2), End = _baseDate.AddHours(3)};
            _manager.AddEvent(e1);
            _manager.AddEvent(e2);

            bool result = _manager.DeleteEvent(e2.Id);

            List<Event> stored = _storage.LoadAll();
            Assert.True(result);
            Assert.Equal(3, _storage.SaveAllCount);
            Assert.Single(stored);
            Assert.Equal(e1.Id, stored[0].Id);
        }

        [Fact]
        public void DeleteEvent_NonExistingId_DoesNotCallSaveAll()
        {
            _manager.AddEvent(new Event {Name = "Keep", Start = _baseDate, End = _baseDate.AddHours(1)});

            bool result = _manager.DeleteEvent(Guid.NewGuid());

            Assert.False(result);
            Assert.Equal(1, _storage.SaveAllCount);
            Assert.Single(_storage.LoadAll());
        }

        [Fact]
        public void ReadAndSearchOperations_DoNotTriggerSaveAll()
        {
            Event ev = new Event {Name = "Searchable", Category = "Work", Start = _baseDate, End = _baseDate.AddHours(1)};
            _manager.AddEvent(ev);

            _ = _manager.GetAllEvents();
            _ = _manager.GetEventById(ev.Id);
            _ = _manager.GetEventsByName("Search");
            _ = _manager.GetEventsByCategory("Work");
            _ = _manager.GetEventsByDate(_baseDate);
            _ = _manager.GetEventsbyRange(_baseDate.AddDays(-1), _baseDate.AddDays(1));
            _ = _manager.HasConflict(ev);

            Assert.Equal(1, _storage.SaveAllCount);
        }
    }
}