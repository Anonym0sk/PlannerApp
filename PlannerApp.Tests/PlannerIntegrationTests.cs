using PlannerApp.Data;
using PlannerApp.Tests.Helpers;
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
        private readonly DateTime _baseTime = TestEventFactory.BaseDate;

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

        public void Dispose()
        {
            if (Directory.Exists(_tmpDir))
                Directory.Delete(_tmpDir, true);
        }

        [Fact]
        public void FullCrudLifecycle_AcrossAppRestarts_PersistsAllChanges()
        {
            Event firstEvent = TestEventFactory.CreateEvent();
            Event secondEvent = TestEventFactory.CreateEvent(start: _baseTime.AddHours(2));
            Event updatedFirstEvent = TestEventFactory.CreateEvent(
                id: firstEvent.Id,
                name: "Extended bird watching",
                category: "Entertainment",
                description: "Today i wanna see a swallow",
                notes: "Be excited",
                start: _baseTime.AddDays(-1)
            );

            Assert.True(_manager.AddEvent(firstEvent));
            Assert.True(_manager.AddEvent(secondEvent));
            Assert.True(_manager.UpdateEvent(updatedFirstEvent));
            Assert.True(_manager.DeleteEvent(secondEvent.Id));

            EventManager restartedManager = RestartApp();
            List<Event> events = restartedManager.GetAllEvents();

            Event persisted = Assert.Single(events);
            EventAssert.AssertEventsEqual(updatedFirstEvent, persisted);
        }

        [Fact]
        public void RestartedManager_DetectsConflictWithPreviouslyPersistedEvent()
        {
            Event firstEvent = TestEventFactory.CreateEvent();
            Event firstEventOverlap = TestEventFactory.CreateEvent(start: _baseTime.AddHours(0.5));

            Assert.True(_manager.AddEvent(firstEvent));

            EventManager restartedManager = RestartApp();

            Assert.False(restartedManager.AddEvent(firstEventOverlap));
            Assert.Single(restartedManager.GetAllEvents());
        }

        [Fact]
        public void FailedOperations_DoNotCorruptPersistedState()
        {
            Event firstEvent = TestEventFactory.CreateEvent();
            Event firstEventOverlap = TestEventFactory.CreateEvent(start: _baseTime.AddHours(0.5));
            Event firstEventNonExistent = TestEventFactory.CreateEvent();

            Assert.True(_manager.AddEvent(firstEvent));
            Assert.False(_manager.AddEvent(firstEventOverlap));
            Assert.False(_manager.UpdateEvent(firstEventNonExistent));
            Assert.False(_manager.DeleteEvent(firstEventNonExistent.Id));

            EventManager restartedManager = RestartApp();
            List<Event> events = restartedManager.GetAllEvents();

            Event persisted = Assert.Single(events);
            EventAssert.AssertEventsEqual(firstEvent, persisted);
        }

        [Fact]
        public void DeleteAllEvents_PersistsEmptyStateAcrossRestart()
        {
            Event firstEvent = TestEventFactory.CreateEvent();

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
            Event firstEvent = TestEventFactory.CreateEvent();
            Event secondEvent = TestEventFactory.CreateEvent(
                name: "Dentist Appointment",
                category: "Health",
                description: "Routine check-up",
                notes: "Bring insurance card",
                start: _baseTime.AddHours(2)
            );

            Assert.True(_manager.AddEvent(firstEvent));
            Assert.True(_manager.AddEvent(secondEvent));

            EventManager restartedManager = RestartApp();

            Event conflictingUpdate = TestEventFactory.CreateEvent(
                id: firstEvent.Id,
                name: firstEvent.Name,
                category: firstEvent.Category,
                description: firstEvent.Description,
                notes: firstEvent.Notes,
                start: _baseTime.AddHours(2.5)
            );
            Assert.False(restartedManager.UpdateEvent(conflictingUpdate));

            Event validUpdate = TestEventFactory.CreateEvent(
                id: firstEvent.Id,
                name: "Late bird watching",
                category: firstEvent.Category,
                description: firstEvent.Description,
                notes: firstEvent.Notes,
                start: _baseTime.AddMinutes(15)
            );
            Assert.True(restartedManager.UpdateEvent(validUpdate));

            EventManager secondRestartManager = RestartApp();
            Event? persistedFirst = secondRestartManager.GetEventById(firstEvent.Id);
            Assert.NotNull(persistedFirst);
            EventAssert.AssertEventsEqual(validUpdate, persistedFirst);
        }

        [Fact]
        public void RestartedManager_QueryMethods_WorkOnPersistedEvents()
        {
            Event matchingEvent = TestEventFactory.CreateEvent();
            Event otherDayEvent = TestEventFactory.CreateEvent(
                name: "Dentist Appointment",
                category: "Health",
                description: "Routine check-up",
                notes: "Bring insurance card",
                start: _baseTime.AddDays(3).AddHours(2)
            );

            Assert.True(_manager.AddEvent(matchingEvent));
            Assert.True(_manager.AddEvent(otherDayEvent));

            EventManager restartedManager = RestartApp();

            List<Event> byCategory = restartedManager.GetEventsByCategory("hobby");
            Event foundByCategory = Assert.Single(byCategory);
            EventAssert.AssertEventsEqual(matchingEvent, foundByCategory);

            List<Event> byDate = restartedManager.GetEventsByDate(_baseTime.Date);
            Event foundByDate = Assert.Single(byDate);
            EventAssert.AssertEventsEqual(matchingEvent, foundByDate);
        }
    }
}