using System;
using System.Collections.Generic;

namespace Blueprint41.Persistence
{
    public class ResultCursor
    {
        internal ResultCursor() : this(new AsyncResultCursor()) { }
        internal ResultCursor(AsyncResultCursor cursor) => _cursor = cursor;

        private readonly AsyncResultCursor _cursor;

        public Record Current => _cursor.Current;
        internal object CurrentInternal => _cursor.CurrentInternal;
        public string[] Keys() => Driver.RunBlocking(_cursor.KeysAsync, "ResultCursor.Keys()");
        public ResultSummary Consume() => Driver.RunBlocking(_cursor.ConsumeAsync, "ResultCursor.Consume()");
        public Record Peek() => Driver.RunBlocking(_cursor.PeekAsync, "ResultCursor.Peek()");
        internal object PeekInternal() => Driver.RunBlocking(_cursor.PeekAsyncInternal, "ResultCursor.PeekInternal()");
        public Counters Statistics() => Driver.RunBlocking(_cursor.StatisticsAsync, "ResultCursor.Statistics()");
        public bool Fetch() => Driver.RunBlocking(_cursor.FetchAsync, "ResultCursor.Fetch()");
        public Record First() => Driver.RunBlocking(_cursor.FirstAsync, "ResultCursor.First()");
        public Record? FirstOrDefault() => Driver.RunBlocking(_cursor.FirstOrDefaultAsync, "ResultCursor.FirstOrDefault()");
        public List<Record> ToList() => Driver.RunBlocking(_cursor.ToListAsync, "ResultCursor.ToList()");
        public List<T> ToList<T>(Func<Record, T> selector) => Driver.RunBlocking(() => _cursor.ToListAsync(selector), "ResultCursor.ToList<T>(Func<Record, T> selector)");
        internal List<object> ToListInternal() => Driver.RunBlocking(_cursor.ToListAsyncInternal, "ResultCursor.ToListInternal()");
        internal List<T> ToListInternal<T>(Func<object, T> selector) => Driver.RunBlocking(() => _cursor.ToListAsyncInternal(selector), "ResultCursor.ToListInternal<T>(Func<object, T> selector)");
    }
}
