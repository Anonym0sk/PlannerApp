using PlannerApp;
using PlannerApp.Tests.Fakes;
using PlannerApp.Tests.Helpers;
using System;
using System.Collections.Generic;
using Xunit;


namespace PlannerApp.Tests
{
    public class EventManagerTests
    {
        private readonly FakeEventStorage _storage;
        private readonly EventManager _manager;
        private readonly DateTime _baseDate = TestEventFactory.BaseDate;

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
            Event newEvent = TestEventFactory.CreateEvent();

            Assert.True(_manager.AddEvent(newEvent));

            List<Event> all = _manager.GetAllEvents();

            Assert.Single(all);
            Assert.NotEqual(Guid.Empty, all[0].Id);
            EventAssert.AssertEventsEqual(newEvent, all[0]);
        }

        [Fact]
        public void AddEvent_MultipleEvents_AssignsUniqueSequentialIds()
        {
            Event e1 = TestEventFactory.CreateEvent();
            Event e2 = TestEventFactory.CreateEvent(start: _baseDate.Date.AddDays(1));

            _manager.AddEvent(e1);
            _manager.AddEvent(e2);

            Assert.NotEqual(e1.Id, e2.Id);
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        [Fact]
        public void AddEvent_AfterDeletingEvent_StillAssignsUniqueId()
        {
            Event e1 = TestEventFactory.CreateEvent();
            Event e2 = TestEventFactory.CreateEvent(start: _baseDate.Date.AddDays(1));

            _manager.AddEvent(e1);
            _manager.AddEvent(e2);
            _manager.DeleteEvent(e1.Id);

            Event e3 = TestEventFactory.CreateEvent(start: _baseDate.Date.AddDays(2));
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
            Event invalidEvent = TestEventFactory.CreateEvent(end: _baseDate.Date.AddDays(-1)); // End is earlier than Start

            Assert.False(_manager.AddEvent(invalidEvent));
            Assert.Empty(_manager.GetAllEvents());
        }

        [Fact]
        public void AddEvent_ZeroDurationEvent_ReturnsTrueAndDoesNotConflict()
        {
            Event zeroDuration = TestEventFactory.CreateEvent(end: _baseDate); // start = end
            Event secondZeroDuration = TestEventFactory.CreateEvent(end: _baseDate);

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
            _manager.AddEvent(TestEventFactory.CreateEvent(
                start: new DateTime(2026, 11, 2, 10, 0, 0),
                end: new DateTime(2026, 11, 2, 12, 0, 0))
            );

            Event candidate = TestEventFactory.CreateEvent(
                name: "Conflicting",
                start: new DateTime(2026, 11, 2, startHour, startMin, 0),
                end: new DateTime(2026, 11, 2, endHour, endMin, 0)
            );

            Assert.False(_manager.AddEvent(candidate));
            Assert.Single(_manager.GetAllEvents());
        }

        [Theory]
        [InlineData(8, 0, 10, 0)]   // Ends exactly when existing starts (seamless before)
        [InlineData(12, 0, 14, 0)]  // Starts exactly when existing ends (seamless after)
        [InlineData(7, 0, 8, 0)]    // Completely before
        [InlineData(15, 0, 16, 0)]  // Completely after
        public void AddEvent_NonOverlappingAndBoundaryTimeSlots_ReturnsTrue(int startHour, int startMin, int endHour, int endMin)
        {
            _manager.AddEvent(TestEventFactory.CreateEvent(
                start: new DateTime(2026, 11, 2, 10, 0, 0),
                end: new DateTime(2026, 11, 2, 12, 0, 0))
            );

            Event candidate = TestEventFactory.CreateEvent(
                start: new DateTime(2026, 11, 2, startHour, startMin, 0),
                end: new DateTime(2026, 11, 2, endHour, endMin, 0)
            );

            Assert.True(_manager.AddEvent(candidate));
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        [Fact]
        public void AddEvent_NewEventIsAllDay_IgnoresConflictWithTimedEvent()
        {
            _manager.AddEvent(TestEventFactory.CreateEvent());

            Event allDay = TestEventFactory.CreateAllDayEvent();

            Assert.True(_manager.AddEvent(allDay));
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        [Fact]
        public void AddEvent_ExistingEventIsAllDay_DoesNotBlockNewTimedEvent()
        {
            _manager.AddEvent(TestEventFactory.CreateAllDayEvent());

            Event timed = TestEventFactory.CreateEvent();

            Assert.True(_manager.AddEvent(timed));
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        [Fact]
        public void AddEvent_NewEventHasNullEnd_IgnoresConflict()
        {
            _manager.AddEvent(TestEventFactory.CreateEvent());

            Event openEnded = TestEventFactory.CreateOpenEndedEvent();

            Assert.True(_manager.AddEvent(openEnded));
            Assert.Equal(2, _manager.GetAllEvents().Count);
        }

        [Fact]
        public void AddEvent_ExistingEventHasNullEnd_DoesNotBlockNewEvent()
        {
            _manager.AddEvent(TestEventFactory.CreateOpenEndedEvent());

            Event timed = TestEventFactory.CreateEvent();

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
            _manager.AddEvent(TestEventFactory.CreateEvent());

            List<Event> externalList = _manager.GetAllEvents();
            externalList.Clear();

            Assert.Single(_manager.GetAllEvents());
        }

        [Fact]
        public void GetEventById_ExistingId_ReturnsCorrectEvent()
        {
            Event ev = TestEventFactory.CreateEvent();
            _manager.AddEvent(ev);

            Event? found = _manager.GetEventById(ev.Id);

            Assert.NotNull(found);
            Assert.Equal(ev.Name, found.Name);
        }

        [Fact]
        public void GetEventById_InvalidId_ReturnsNull()
        {
            Guid invalidId = Guid.Empty;
            _manager.AddEvent(TestEventFactory.CreateEvent());

            Assert.Null(_manager.GetEventById(invalidId));
        }

        [Fact]
        public void GetEventById_NonExistingId_ReturnsNull()
        {
            Guid invalidId = Guid.NewGuid();
            _manager.AddEvent(TestEventFactory.CreateEvent());

            Assert.Null(_manager.GetEventById(invalidId));
        }

        [Fact]
        public void GetEventsByName_PartialAndCaseInsensitive_ReturnsMatches()
        {
            _manager.AddEvent(TestEventFactory.CreateEvent(name: "Team Meeting"));
            _manager.AddEvent(TestEventFactory.CreateEvent(name: "Grandma visit", start: _baseDate.Date.AddDays(1)));

            List<Event> results = _manager.GetEventsByName("grandma");

            Assert.Single(results);
            Assert.Equal("Grandma visit", results[0].Name);
        }

        [Fact]
        public void GetEventsByName_NoMatch_ReturnsEmptyList()
        {
            _manager.AddEvent(TestEventFactory.CreateEvent(name: "Team Meeting"));

            List<Event> results = _manager.GetEventsByName("Vacation");

            Assert.Empty(results);
        }

        [Fact]
        public void GetEventsByCategory_PartialAndCaseInsensitive_ReturnsMatches()
        {
            _manager.AddEvent(TestEventFactory.CreateEvent(name: "E1", category: "Health and Medical"));
            _manager.AddEvent(TestEventFactory.CreateEvent(name: "E2", category: "Work", start: _baseDate.Date.AddDays(1)));
            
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
            _manager.AddEvent(TestEventFactory.CreateEvent());

            Assert.Empty(_manager.GetEventsByName(query!));
            Assert.Empty(_manager.GetEventsByCategory(query!));
        }

        [Fact]
        public void GetEventsByDate_MatchesRegardlessOfTimeOfDay()
        {
            _manager.AddEvent(TestEventFactory.CreateEvent());
            _manager.AddEvent(TestEventFactory.CreateEvent(start: _baseDate.AddHours(1)));
            _manager.AddEvent(TestEventFactory.CreateEvent(start: new DateTime(2026, 11, 3, 0, 0, 0)));

            List<Event> results = _manager.GetEventsByDate(_baseDate);

            Assert.Equal(2, results.Count);
        }

        [Fact]
        public void GetEventsByDate_MultiDayEvent_MatchesMiddleDay()
        {
            Event sixDayEvent = TestEventFactory.CreateEvent(end: _baseDate.Date.AddDays(6));
            _manager.AddEvent(sixDayEvent);

            List<Event> middleDayResults = _manager.GetEventsByDate(_baseDate.Date.AddDays(3));

            Assert.Single(middleDayResults);
            Assert.Equal(sixDayEvent.Id, middleDayResults[0].Id);
        }

        [Fact]
        public void GetEventsbyRange_IncludesBoundariesAndExcludesOutside()
        {
            DateTime rangeStart = new DateTime(2026, 11, 10, 0, 0, 0);
            DateTime rangeEnd = new DateTime(2026, 11, 20, 23, 59, 59);

            _manager.AddEvent(TestEventFactory.CreateOpenEndedEvent(name: "Before", start: rangeStart.AddSeconds(-1)));
            _manager.AddEvent(TestEventFactory.CreateOpenEndedEvent(name: "OnStart", start: rangeStart));
            _manager.AddEvent(TestEventFactory.CreateOpenEndedEvent(name: "Inside", start: new DateTime(2026, 11, 15)));
            _manager.AddEvent(TestEventFactory.CreateOpenEndedEvent(name: "OnEnd", start: rangeEnd));
            _manager.AddEvent(TestEventFactory.CreateOpenEndedEvent(name: "After", start: rangeEnd.AddSeconds(1)));

            List<Event> results = _manager.GetEventsbyRange(rangeStart, rangeEnd);

            Assert.Equal(3, results.Count);
            Assert.Contains(results, e => e.Name == "OnStart");
            Assert.Contains(results, e => e.Name == "Inside");
            Assert.Contains(results, e => e.Name == "OnEnd");
        }

        [Fact]
        public void GetEventsbyRange_EventStartingBeforeRangeButEndingInside_IsIncluded()
        {
            DateTime rangeStart = new DateTime(2026, 11, 10, 0, 0, 0);
            DateTime rangeEnd = new DateTime(2026, 11, 20, 23, 59, 59);

            Event overlappingStart = TestEventFactory.CreateEvent(
                start: new DateTime(2026, 11, 8, 10, 0, 0),
                end: new DateTime(2026, 11, 12, 10, 0, 0)
            );

            _manager.AddEvent(overlappingStart);

            List<Event> results = _manager.GetEventsbyRange(rangeStart, rangeEnd);

            Assert.Single(results);
            Assert.Equal(overlappingStart.Id, results[0].Id);
        }

        [Fact]
        public void GetEventsbyRange_StartAfterEnd_ReturnsEmptyList()
        {
            _manager.AddEvent(TestEventFactory.CreateEvent());

            List<Event> results = _manager.GetEventsbyRange(_baseDate.AddDays(5), _baseDate.AddDays(-5));

            Assert.Empty(results);
        }

        // ==========================================
        // 4. UPDATE EVENT TESTS
        // ==========================================

        [Fact]
        public void UpdateEvent_ValidChangesAndSameTime_UpdatesAllPropertiesAndReturnsTrue()
        {
            Event original = TestEventFactory.CreateEvent();

            Event updated = TestEventFactory.CreateAllDayEvent(
                id: original.Id,
                name: "New Name",
                category: "New Cat",
                description: "New Desc",
                notes: "New Notes",
                start: _baseDate.Date.AddDays(5),
                end: _baseDate.Date.AddDays(6)
            );
            _manager.AddEvent(original);

            Assert.True(_manager.UpdateEvent(updated));

            Event? saved = _manager.GetEventById(original.Id);
            
            Assert.NotNull(saved);
            EventAssert.AssertEventsEqual(updated, saved);
        }

        [Fact]
        public void UpdateEvent_MovedToNewFreeSlot_FreesOldSlotForNewEvents()
        {
            Event e1 = TestEventFactory.CreateEvent(
                name: "Movable",
                start: new DateTime(2026, 11, 2, 10, 0, 0),
                end: new DateTime(2026, 11, 2, 11, 0, 0)
            );
            _manager.AddEvent(e1);

            // Move e1 from 10:00-11:00 to 14:00-15:00
            Event moved = TestEventFactory.CreateEvent(
                id: e1.Id,
                name: "Movable",
                start: new DateTime(2026, 11, 2, 14, 0, 0),
                end: new DateTime(2026, 11, 2, 15, 0, 0)
            );
            
            Assert.True(_manager.UpdateEvent(moved));

            // Original 10:00-11:00 slot must now be available
            Event replacement = TestEventFactory.CreateEvent(
                name: "Replacement",
                start: new DateTime(2026, 11, 2, 10, 0, 0),
                end: new DateTime(2026, 11, 2, 11, 0, 0)
            );
            
            Assert.True(_manager.AddEvent(replacement));
        }

        [Fact]
        public void UpdateEvent_MovedToConflictingSlot_ReturnsFalseAndPreservesOriginalData()
        {
            Event event1 = TestEventFactory.CreateEvent();
            Event event2 = TestEventFactory.CreateEvent(
                name: "I will not be changed",
                start: new DateTime(2026, 11, 2, 12, 0, 0),
                end: new DateTime(2026, 11, 2, 13, 0, 0)
            ); 

            _manager.AddEvent(event1);
            _manager.AddEvent(event2);

            Event conflictingUpdate = TestEventFactory.CreateEvent(  // time conflict with event1
                id: event2.Id,
                name: "Changed Name That Should Not Save"
            );

            Assert.False(_manager.UpdateEvent(conflictingUpdate));

            Event? event2AfterFailedUpdate = _manager.GetEventById(event2.Id);

            Assert.Equal("I will not be changed", event2AfterFailedUpdate?.Name);
            Assert.Equal(new DateTime(2026, 11, 2, 12, 0, 0), event2AfterFailedUpdate?.Start);
        }

        [Fact]
        public void UpdateEvent_EndBeforeStart_ReturnsFalseAndPreservesOriginal()
        {
            Event original = TestEventFactory.CreateEvent(name: "Valid Event");

            _manager.AddEvent(original);

            Event invalidUpdate = TestEventFactory.CreateEvent(
                id: original.Id,
                name: "Corrupted",
                start: _baseDate.AddHours(3),
                end: _baseDate.AddHours(1)  // invalid range
            );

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
            Event nonExisting = TestEventFactory.CreateEvent();

            Assert.False(_manager.UpdateEvent(nonExisting));
        }

        [Fact]
        public void UpdateEvent_TimedEventOverlappingItsOwnPreviousSlot_ReturnsTrue()
        {
            Event original = TestEventFactory.CreateEvent();
            Event updated = TestEventFactory.CreateEvent(
                id: original.Id,
                start: _baseDate.AddHours(0.5),
                end: _baseDate.AddHours(1.5)
            );
            _manager.AddEvent(original);

            Assert.True(_manager.UpdateEvent(updated));
            Event? saved = _manager.GetEventById(original.Id);
            Assert.NotNull(saved);
            EventAssert.AssertEventsEqual(updated, saved);
        }

        // ==========================================
        // 5. DELETE EVENT TESTS
        // ==========================================

        [Fact]
        public void DeleteEvent_ExistingId_RemovesOnlyTargetEventAndReturnsTrue()
        {
            Event e1 = TestEventFactory.CreateEvent();
            Event e2 = TestEventFactory.CreateEvent(start: _baseDate.AddHours(5));

            _manager.AddEvent(e1);
            _manager.AddEvent(e2);

            Assert.True(_manager.DeleteEvent(e2.Id));
            Assert.Single(_manager.GetAllEvents());
            Assert.Null(_manager.GetEventById(e2.Id));
            Assert.NotNull(_manager.GetEventById(e1.Id));
        }

        [Fact]
        public void DeleteEvent_SameIdTwice_SecondCallReturnsFalse()
        {
            Event e1 = TestEventFactory.CreateEvent();

            _manager.AddEvent(e1);

            Assert.True(_manager.DeleteEvent(e1.Id));
            Assert.False(_manager.DeleteEvent(e1.Id));
        }

        [Fact]
        public void DeleteEvent_InvalidId_ReturnsFalse()
        {
            Guid invalidId = Guid.Empty;
            _manager.AddEvent(TestEventFactory.CreateEvent());

            Assert.False(_manager.DeleteEvent(invalidId));
        }

        [Fact]
        public void DeleteEvent_NonExistingId_ReturnsFalse()
        {
            Guid invalidId = Guid.NewGuid();
            _manager.AddEvent(TestEventFactory.CreateEvent());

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
        public void Constructor_StorageReturnsNull_InitializesEmptyList()
        {
            EventManager manager = new EventManager(new NullReturningStorage());
            Assert.Empty(manager.GetAllEvents());
        }

        [Fact]
        public void Constructor_LoadsExistingEventsFromStorage()
        {
            List<Event> initialEvents = new List<Event> {
                TestEventFactory.CreateEvent(name: "Persisted 1"),
                TestEventFactory.CreateEvent(name: "Persisted 2", start: _baseDate.AddHours(5))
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

            List<Event> initialEvents = new List<Event> {TestEventFactory.CreateEvent(id: existingId)};

            FakeEventStorage preloadedStorage = new FakeEventStorage(initialEvents);
            EventManager managerWithData = new EventManager(preloadedStorage);

            Event newEvent = TestEventFactory.CreateEvent(start: _baseDate.AddHours(8));
            managerWithData.AddEvent(newEvent);

            Assert.Equal(2, managerWithData.GetAllEvents().Count);
            Assert.NotNull(managerWithData.GetEventById(existingId));
            Assert.NotEqual(existingId, newEvent.Id);
            Assert.Equal(1, preloadedStorage.SaveAllCount);
        }

        [Fact]
        public void AddEvent_ValidEvent_PersistsAllPropertiesToStorage()
        {
            Event e = TestEventFactory.CreateEvent();

            _manager.AddEvent(e);
            List<Event> stored = _storage.LoadAll();

            Assert.Equal(1, _storage.SaveAllCount);
            Assert.Single(stored);
            EventAssert.AssertEventsEqual(e, stored[0]);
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
            Event invalid = TestEventFactory.CreateEvent(end: _baseDate.AddHours(-5));

            _manager.AddEvent(invalid);

            Assert.Equal(0, _storage.SaveAllCount);
            Assert.Empty(_storage.LoadAll());
        }

        [Fact]
        public void AddEvent_ConflictingEvent_DoesNotCallSaveAll()
        {
            _manager.AddEvent(TestEventFactory.CreateEvent());
            Event conflicting = TestEventFactory.CreateEvent(start: _baseDate.AddHours(-1), end: _baseDate.AddHours(3));

            Assert.False(_manager.AddEvent(conflicting));
            Assert.Equal(1, _storage.SaveAllCount);
            Assert.Single(_storage.LoadAll());
        }

        [Fact]
        public void UpdateEvent_ValidEvent_PersistsAllUpdatedPropertiesToStorage()
        {
            Event ev = TestEventFactory.CreateEvent();

            _manager.AddEvent(ev);

            Event updated = TestEventFactory.CreateAllDayEvent(
                id: ev.Id,
                name: "After",
                category: "NewCat",
                description: "Updated Desc",
                notes: "Updated Notes",
                start: _baseDate.AddHours(3),
                end: _baseDate.AddHours(4)
            );
            Assert.True(_manager.UpdateEvent(updated));

            List<Event> stored = _storage.LoadAll();

            Assert.Equal(2, _storage.SaveAllCount);
            Assert.Single(stored);
            EventAssert.AssertEventsEqual(updated, stored[0]);
        }

        [Fact]
        public void UpdateEvent_NonExistingId_DoesNotCallSaveAll()
        {
            _manager.AddEvent(TestEventFactory.CreateEvent());
            Event ghost = TestEventFactory.CreateEvent(start: _baseDate.AddHours(3));

            Assert.False(_manager.UpdateEvent(ghost));
            Assert.Equal(1, _storage.SaveAllCount);
        }

        [Fact]
        public void UpdateEvent_ConflictingSlot_DoesNotCallSaveAllAndPreservesStoredData()
        {
            Event e1 = TestEventFactory.CreateEvent();
            Event e2 = TestEventFactory.CreateEvent(name: "next one", start: _baseDate.AddHours(3));

            _manager.AddEvent(e1);
            _manager.AddEvent(e2);

            Event conflictingUpdate = TestEventFactory.CreateEvent(id: e2.Id, name: "Should Not Persist");

            Assert.False(_manager.UpdateEvent(conflictingUpdate));
            Assert.Equal(2, _storage.SaveAllCount);
            Assert.Equal("next one", _storage.LoadAll().Find(e => e.Id == e2.Id)?.Name);
        }

        [Fact]
        public void DeleteEvent_ExistingEvent_PersistsDeletionToStorage()
        {
            Event e1 = TestEventFactory.CreateEvent();
            Event e2 = TestEventFactory.CreateEvent(name: "next one", start: _baseDate.AddHours(3));

            _manager.AddEvent(e1);
            _manager.AddEvent(e2);

            Assert.True(_manager.DeleteEvent(e2.Id));

            List<Event> stored = _storage.LoadAll();
            Assert.Equal(3, _storage.SaveAllCount);
            Assert.Single(stored);
            Assert.Equal(e1.Id, stored[0].Id);
        }

        [Fact]
        public void DeleteEvent_NonExistingId_DoesNotCallSaveAll()
        {
            _manager.AddEvent(TestEventFactory.CreateEvent());

            Assert.False(_manager.DeleteEvent(Guid.NewGuid()));
            Assert.Equal(1, _storage.SaveAllCount);
            Assert.Single(_storage.LoadAll());
        }

        [Fact]
        public void ReadAndSearchOperations_DoNotTriggerSaveAll()
        {
            Event ev = TestEventFactory.CreateEvent(name: "Searchable", category: "Work");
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