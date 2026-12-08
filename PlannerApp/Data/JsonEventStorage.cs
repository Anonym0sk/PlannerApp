using System;
using System.Text.Json;

namespace PlannerApp.Data
{
    public class JsonEventStorage : IEventStorage
    {
        private readonly string _filePath;
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true
        };

        public JsonEventStorage(string filePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

            _filePath = filePath;
        }

        public List<Event> LoadAll()
        {
            if (!File.Exists(_filePath))
                return new List<Event>();

            List<Event>? events;

            string json = File.ReadAllText(_filePath);

            if (string.IsNullOrWhiteSpace(json))
                return new List<Event>();

            events = JsonSerializer.Deserialize<List<Event>>(json, _jsonOptions);

            return events ?? new List<Event>();
        }

        public void SaveAll(IEnumerable<Event> events)
        {
            ArgumentNullException.ThrowIfNull(events);

            string? dir = Path.GetDirectoryName(_filePath);

            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string json = JsonSerializer.Serialize(events, _jsonOptions);

            File.WriteAllText(_filePath, json);
            
        }
    }
}
