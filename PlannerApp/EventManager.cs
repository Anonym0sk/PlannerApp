using PlannerApp.Data;
using System;
using System.Collections.Generic;

namespace PlannerApp
{
    public class EventManager
    {
        private readonly List<Event> _events;
        private readonly IEventStorage _storage;

        public EventManager(IEventStorage storage)
        {
            ArgumentNullException.ThrowIfNull(storage);

            _storage = storage;
            _events = _storage.LoadAll() ?? new List<Event>();
        }

        public bool AddEvent(Event newEvent)
        {
            // Guard against null input or invalid time range (End before Start)
            if (newEvent == null || IsInvalidTimeRange(newEvent) || HasConflict(newEvent))
                return false;

            _events.Add(newEvent);
            _storage.SaveAll(_events);

            return true;
        }

        public List<Event> GetAllEvents()
        {
            return new List<Event>(_events);
        }

        public Event? GetEventById(Guid id)
        {
            foreach (Event e in _events)
            {
                if (e.Id == id)
                    return e;
            }
            return null;
        }

        public List<Event> GetEventsByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return new List<Event>();

            List<Event> matchingEvents = new List<Event>();

            foreach (Event e in _events)
            {
                if (e.Name != null &&
                    e.Name.Contains(name, StringComparison.OrdinalIgnoreCase))
                {
                    matchingEvents.Add(e);
                }
            }
            return matchingEvents;
        }

        public List<Event> GetEventsByCategory(string category)
        {
            if (string.IsNullOrWhiteSpace(category))
                return new List<Event>();

            List<Event> matchingEvents = new List<Event>();

            foreach (Event e in _events)
            {
                if (e.Category != null &&
                    e.Category.Contains(category, StringComparison.OrdinalIgnoreCase))
                {
                    matchingEvents.Add(e);
                }
            }
            return matchingEvents;
        }

        public List<Event> GetEventsByDate(DateTime date)
        {
            return GetEventsbyRange(date, date);
        }

        public List<Event> GetEventsbyRange(DateTime from, DateTime to)
        {
            List<Event> matchingEvents = new List<Event>();

            foreach (Event e in _events)
            {
                DateTime eventEnd = e.End ?? e.Start;

                if (e.Start.Date <= to.Date && from.Date <= eventEnd.Date)
                    matchingEvents.Add(e);
            }
            return matchingEvents;
        }

        public bool UpdateEvent(Event updatedEvent)
        {
            if (updatedEvent == null || IsInvalidTimeRange(updatedEvent))
                return false;

            Event? toUpdate = GetEventById(updatedEvent.Id);

            if (toUpdate == null || HasConflict(updatedEvent))
                return false;

            toUpdate.Name = updatedEvent.Name;
            toUpdate.Category = updatedEvent.Category;
            toUpdate.Description = updatedEvent.Description;
            toUpdate.Notes = updatedEvent.Notes;
            toUpdate.Start = updatedEvent.Start;
            toUpdate.End = updatedEvent.End;
            toUpdate.IsAllDay = updatedEvent.IsAllDay;

            _storage.SaveAll(_events);

            return true;
        }

        public bool DeleteEvent(Guid id)
        {
            Event? toDelete = GetEventById(id);

            if (toDelete == null)
                return false;

            _events.Remove(toDelete);
            _storage.SaveAll(_events);

            return true;
        }

        public bool HasConflict(Event newEvent)
        {
            if (newEvent == null || newEvent.IsAllDay || newEvent.End == null)
                return false;

            foreach (Event e in _events)
            {
                if (e.Id == newEvent.Id || e.IsAllDay || e.End == null)
                    continue;

                if (e.Start < newEvent.End && newEvent.Start < e.End)
                    return true;
            }
            return false;
        }

        private bool IsInvalidTimeRange(Event ev)
        {
            return !ev.IsAllDay && ev.End.HasValue && ev.End.Value < ev.Start;
        }
    }
}