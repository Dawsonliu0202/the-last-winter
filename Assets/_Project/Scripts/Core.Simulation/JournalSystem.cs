using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class JournalSystem
    {
        private readonly List<JournalEntryRecord> _entries = new List<JournalEntryRecord>();
        private readonly HashSet<string> _recordedKeys = new HashSet<string>(StringComparer.Ordinal);

        public IReadOnlyList<JournalEntryRecord> Entries => _entries;

        public JournalSystem()
        {
            // Initial opening note on Day 1
            TryAddEntry(
                "intro_day1",
                new GameTime(1, 390, 0, TimePeriod.Dawn),
                "六点半，高架桥下",
                "为了赔那场官司，老破小卖了，兜里只剩十二块。身上是军大衣，背后是旧背囊，手里有把消防斧。先在桥洞活下去。",
                sanity: 100f,
                bus: null);
        }

        public void ClearAndLoad(IEnumerable<JournalEntryRecord> records)
        {
            _entries.Clear();
            _recordedKeys.Clear();
            if (records == null) return;
            foreach (var r in records)
            {
                _entries.Add(r);
                _recordedKeys.Add(r.Title);
            }
        }

        public bool TryAddEntry(string uniqueKey, GameTime time, string title, string text, float sanity, IEventBus bus)
        {
            if (string.IsNullOrEmpty(uniqueKey) || _recordedKeys.Contains(uniqueKey)) return false;
            _recordedKeys.Add(uniqueKey);

            bool distorted = sanity < 50f;
            string finalText = distorted ? text + "（字迹颤抖歪斜，墨水被冻得发虚……）" : text;

            var record = new JournalEntryRecord
            {
                Day = time.Day,
                Clock = time.FormatClock(),
                Title = title,
                Text = finalText,
                DistortedByLowSanity = distorted
            };
            _entries.Add(record);
            bus?.Publish(new AudioCueEvent(AudioCueId.JournalWrite));
            bus?.Publish(new JournalEntryAddedEvent(record));
            return true;
        }
    }
}
