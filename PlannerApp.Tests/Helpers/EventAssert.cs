using System;

namespace PlannerApp.Tests.Helpers
{
    public static class EventAssert
    {
        public static void AssertEventsEqual(Event expected, Event actual)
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
    }
}
