using PlannerApp.Tests.Helpers;
using System;
using System.Collections.Generic;
using System.Text;

namespace PlannerApp.Tests
{
    public class EventTests
    {
        [Fact]
        public void StringProperties_WhenSetToNull_NormalizeToEmptyString()
        {
            Event ev = TestEventFactory.CreateEvent
            (
                name: null!,
                category: null!,
                description: null!,
                notes: null!
            );

            Assert.Multiple(
                () => Assert.Equal("", ev.Name),
                () => Assert.Equal("", ev.Category),
                () => Assert.Equal("", ev.Description),
                () => Assert.Equal("", ev.Notes)
            );
        }
    }
}
