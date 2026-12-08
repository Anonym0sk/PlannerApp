using PlannerApp.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Xunit;

namespace PlannerApp.Tests
{
    public class PlannerIntegrationTests : IDisposable
    {
        private readonly string _tmpDir;
        private readonly string _filePath;
        private readonly JsonEventStorage _storage;
        private readonly EventManager _manager;
        private readonly DateTime _baseTime = new DateTime(2026, 5, 10, 9, 0, 0);

        public PlannerIntegrationTests()
        {
            _tmpDir = Path.Combine(Path.GetTempPath(), $"PlannerApp_IntegrationTest_{Guid.NewGuid()}");
            _filePath = Path.Combine(_tmpDir, "events.json");
            _storage = new JsonEventStorage(_filePath);
            _manager = new EventManager(_storage);
        }

        private EventManager RestartApp()
        {
            JsonEventStorage newStorage = new JsonEventStorage(_filePath);
            return new EventManager(newStorage);
        }

        private static void AssertEventsEqual(Event expected, Event actual)
        {
            Assert.Equal(expected.Id, actual.Id);
            Assert.Equal(expected.Name, actual.Name);
            Assert.Equal(expected.Category, actual.Category);
            Assert.Equal(expected.Description, actual.Description);
            Assert.Equal(expected.Notes, actual.Notes);
            Assert.Equal(expected.Start, actual.Start);
            Assert.Equal(expected.End, actual.End);
            Assert.Equal(expected.IsAllDay, actual.IsAllDay);
        }

        public void Dispose()
        {
            if (Directory.Exists(_tmpDir))
                Directory.Delete(_tmpDir, true);
        }

        [Fact]
        public void FullCrudLifecycle_AcrossAppRestarts_PersistsAllChanges()
        {
            Event firstEvent = new Event
            {
                Name = "Bird watching",
                Category = "Hobby",
                Description = "Today i wanna see a raven",
                Notes = "Prepare camera",
                Start = _baseTime,
                End = _baseTime.AddHours(1),
                IsAllDay = false
            };
            Event secondEvent = new Event
            {
                Name = "Dentist Appointment",
                Category = "Health",
                Description = "Routine check-up",
                Notes = "Bring insurance card",
                Start = _baseTime.AddDays(5),
                End = _baseTime.AddDays(5).AddHours(1),
                IsAllDay = false
            };
            Event updatedFirstEvent = new Event
            {
                Id = firstEvent.Id,
                Name = "Extended bird watching",
                Category = "Entertainment",
                Description = "Today i wanna see a swallow",
                Notes = "Be excited",
                Start = _baseTime.AddDays(-1),
                End = null,
                IsAllDay = true
            };

            Assert.True(_manager.AddEvent(firstEvent));
            Assert.True(_manager.AddEvent(secondEvent));
            Assert.True(_manager.UpdateEvent(updatedFirstEvent));
            Assert.True(_manager.DeleteEvent(secondEvent.Id));

            EventManager restartedManager = RestartApp();
            List<Event> events = restartedManager.GetAllEvents();

            Event persisted = Assert.Single(events);
            AssertEventsEqual(updatedFirstEvent, persisted);
        }

        [Fact]
        public void RestartedManager_DetectsConflictWithPreviouslyPersistedEvent()
        {
            Event firstEvent = new Event
            {
                Name = "Bird watching",
                Category = "Hobby",
                Description = "Today i wanna see a raven",
                Notes = "Prepare camera",
                Start = _baseTime,
                End = _baseTime.AddHours(1),
                IsAllDay = false
            };
            Event firstEventOverlap = new Event
            {
                Name = "Bird watching",
                Category = "Hobby",
                Description = "Today i wanna see a raven",
                Notes = "Prepare camera",
                Start = _baseTime.AddHours(0.5),
                End = _baseTime.AddHours(1),
                IsAllDay = false
            };

            Assert.True(_manager.AddEvent(firstEvent));

            EventManager restartedManager = RestartApp();

            Assert.False(restartedManager.AddEvent(firstEventOverlap));
            Assert.Single(restartedManager.GetAllEvents());
        }

        [Fact]
        public void FailedOperations_DoNotCorruptPersistedState()
        {
            Event firstEvent = new Event
            {
                Name = "Bird watching",
                Category = "Hobby",
                Description = "Today i wanna see a raven",
                Notes = "Prepare camera",
                Start = _baseTime,
                End = _baseTime.AddHours(1),
                IsAllDay = false
            };
            Event firstEventOverlap = new Event
            {
                Name = "Bird watching",
                Category = "Hobby",
                Description = "Today i wanna see a raven",
                Notes = "Prepare camera",
                Start = _baseTime.AddHours(0.5),
                End = _baseTime.AddHours(1),
                IsAllDay = false
            };
            Event firstEventNonExistent = new Event
            {
                Name = "Illusion",
                Category = "Magic",
                Description = "I don't exist",
                Notes = "You can't see me",
                Start = _baseTime.AddHours(26),
                End = null,
                IsAllDay = true
            };

            Assert.True(_manager.AddEvent(firstEvent));
            Assert.False(_manager.AddEvent(firstEventOverlap));
            Assert.False(_manager.UpdateEvent(firstEventNonExistent));
            Assert.False(_manager.DeleteEvent(Guid.NewGuid())); // deleting non-existent event

            EventManager restartedManager = RestartApp();
            List<Event> events = restartedManager.GetAllEvents();

            Event persisted = Assert.Single(events);
            AssertEventsEqual(firstEvent, persisted);
        }

        [Fact]
        public void DeleteAllEvents_PersistsEmptyStateAcrossRestart()
        {
            Event firstEvent = new Event
            {
                Name = "Bird watching",
                Category = "Hobby",
                Description = "Today i wanna see a raven",
                Notes = "Prepare camera",
                Start = _baseTime,
                End = _baseTime.AddHours(1),
                IsAllDay = false
            };

            Assert.True(_manager.AddEvent(firstEvent));
            Assert.True(_manager.DeleteEvent(firstEvent.Id));

            EventManager restartedManager = RestartApp();
            List<Event> events = restartedManager.GetAllEvents();

            Assert.Empty(events);
        }

        [Fact]
        public void CorruptedStorageFile_OnManagerStartup_ThrowsJsonException()
        {
            Directory.CreateDirectory(_tmpDir);
            File.WriteAllText(_filePath, "{ ");

            Assert.Throws<JsonException>(() => RestartApp());
        }

        [Fact]
        public void RestartedManager_UpdateEvent_EnforcesConflictRulesAcrossPersistedEvents()
        {
            Event firstEvent = new Event
            {
                Name = "Bird watching",
                Category = "Hobby",
                Description = "Today i wanna see a raven",
                Notes = "Prepare camera",
                Start = _baseTime,
                End = _baseTime.AddHours(1),
                IsAllDay = false
            };
            Event secondEvent = new Event
            {
                Name = "Dentist Appointment",
                Category = "Health",
                Description = "Routine check-up",
                Notes = "Bring insurance card",
                Start = _baseTime.AddHours(2),
                End = _baseTime.AddHours(3),
                IsAllDay = false
            };

            Assert.True(_manager.AddEvent(firstEvent));
            Assert.True(_manager.AddEvent(secondEvent));

            EventManager restartedManager = RestartApp();

            Event conflictingUpdate = new Event
            {
                Id = firstEvent.Id,
                Name = firstEvent.Name,
                Category = firstEvent.Category,
                Description = firstEvent.Description,
                Notes = firstEvent.Notes,
                Start = _baseTime.AddHours(2.5),
                End = _baseTime.AddHours(3.5),
                IsAllDay = false
            };
            Assert.False(restartedManager.UpdateEvent(conflictingUpdate));

            Event validUpdate = new Event
            {
                Id = firstEvent.Id,
                Name = "Late bird watching",
                Category = firstEvent.Category,
                Description = firstEvent.Description,
                Notes = firstEvent.Notes,
                Start = _baseTime.AddMinutes(15),
                End = _baseTime.AddHours(1).AddMinutes(15),
                IsAllDay = false
            };
            Assert.True(restartedManager.UpdateEvent(validUpdate));

            EventManager secondRestartManager = RestartApp();
            Event? persistedFirst = secondRestartManager.GetEventById(firstEvent.Id);
            Assert.NotNull(persistedFirst);
            AssertEventsEqual(validUpdate, persistedFirst);
        }

        [Fact]
        public void RestartedManager_QueryMethods_WorkOnPersistedEvents()
        {
            Event matchingEvent = new Event
            {
                Name = "Bird watching",
                Category = "Hobby",
                Description = "Today i wanna see a raven",
                Notes = "Prepare camera",
                Start = _baseTime,
                End = _baseTime.AddHours(1),
                IsAllDay = false
            };
            Event otherDayEvent = new Event
            {
                Name = "Dentist Appointment",
                Category = "Health",
                Description = "Routine check-up",
                Notes = "Bring insurance card",
                Start = _baseTime.AddDays(3),
                End = _baseTime.AddDays(3).AddHours(1),
                IsAllDay = false
            };

            Assert.True(_manager.AddEvent(matchingEvent));
            Assert.True(_manager.AddEvent(otherDayEvent));

            EventManager restartedManager = RestartApp();

            List<Event> byCategory = restartedManager.GetEventsByCategory("hobby");
            Event foundByCategory = Assert.Single(byCategory);
            AssertEventsEqual(matchingEvent, foundByCategory);

            List<Event> byDate = restartedManager.GetEventsByDate(_baseTime.Date);
            Event foundByDate = Assert.Single(byDate);
            AssertEventsEqual(matchingEvent, foundByDate);
        }
    }
}