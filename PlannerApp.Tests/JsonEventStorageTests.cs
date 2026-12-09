using PlannerApp;
using PlannerApp.Data;
using PlannerApp.Tests.Helpers;
using System;
using System.Collections.Generic;
using System.Text.Json;
using Xunit;

namespace PlannerApp.Tests
{
    public class JsonEventStorageTests : IDisposable
    {
        private readonly string _tmpDir;
        private readonly string _filePath;
        private readonly JsonEventStorage _storage;
        private readonly DateTime _baseDate = TestEventFactory.BaseDate;

        public JsonEventStorageTests()
        {
            _tmpDir = Path.Combine(Path.GetTempPath(), $"PlannerApp_Test_{Guid.NewGuid()}");
            _filePath = Path.Combine(_tmpDir, "events.json");
            _storage = new JsonEventStorage(_filePath);
        }  

        public void Dispose()
        {
            if (Directory.Exists(_tmpDir))
                Directory.Delete(_tmpDir, true);
        }

        [Fact]
        public void LoadAll_FileDoesNotExist_ReturnsEmptyList()
        {
            List<Event> result = _storage.LoadAll();

            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public void SaveAllAndLoadAll_ValidEvents_PersistsAndRestoresAllProperties()
        {
            List<Event> eventsToSave = new List<Event> {
                TestEventFactory.CreateEvent(),
                TestEventFactory.CreateAllDayEvent(
                    name: "Public holiday",
                    category: "other",
                    description: "stay home",
                    notes: "don't work",
                    start: _baseDate.AddDays(1))
            };

            _storage.SaveAll(eventsToSave);
            List<Event> loaded = _storage.LoadAll();

            Assert.True(File.Exists(_filePath));
            Assert.Equal(2, loaded.Count);

            EventAssert.AssertEventsEqual(eventsToSave[0], loaded[0]);
            EventAssert.AssertEventsEqual(eventsToSave[1], loaded[1]);
        }

        [Fact]
        public void SaveAll_WhenFileAlreadyExists_OverwritesPreviousContent()
        {
            List<Event> initialEvents = new List<Event> {
                TestEventFactory.CreateEvent(),
                TestEventFactory.CreateEvent(start: _baseDate.AddHours(3))
            };
            List<Event> updatedEvents = new List<Event> {TestEventFactory.CreateEvent()};

            _storage.SaveAll(initialEvents);
            _storage.SaveAll(updatedEvents);
            List<Event> loaded = _storage.LoadAll();

            Assert.Single(loaded);
            Assert.Equal(updatedEvents[0].Id, loaded[0].Id);
        }

        [Fact]
        public void SaveAll_EmptyList_ClearsStoredEvents()
        {
            List<Event> initialEvents = new List<Event> {TestEventFactory.CreateEvent()};

            _storage.SaveAll(initialEvents);
            _storage.SaveAll(new List<Event>());
            List<Event> loaded = _storage.LoadAll();

            Assert.True(File.Exists(_filePath));
            Assert.Empty(loaded);
        }

        [Fact]
        public void LoadAll_EmptyOrWhitespaceFile_ReturnsEmptyList()
        {
            Directory.CreateDirectory(_tmpDir);
            File.WriteAllText(_filePath, "   ");

            List<Event> loaded = _storage.LoadAll();

            Assert.NotNull(loaded);
            Assert.Empty(loaded);
        }

        [Fact]
        public void LoadAll_CorruptedJson_ThrowsJsonException()
        {
            Directory.CreateDirectory(_tmpDir);
            File.WriteAllText(_filePath, "{ invalid json");

            Assert.Throws<JsonException>(() => _storage.LoadAll());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_InvalidFilePath_ThrowsArgumentException(string? invalidPath)
        {
            Assert.ThrowsAny<ArgumentException>(() => new JsonEventStorage(invalidPath!));
        }

        [Fact]
        public void SaveAll_NullEvents_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _storage.SaveAll(null!));
        }

        [Fact]
        public void LoadAll_JsonNullLiteral_ReturnsEmptyList()
        {
            Directory.CreateDirectory(_tmpDir);
            File.WriteAllText(_filePath, "null");

            List<Event> loaded = _storage.LoadAll();

            Assert.NotNull(loaded);
            Assert.Empty(loaded);
        }
    }
}
