using System;
using System.Collections.Generic;
using System.Text;

namespace Ion.Hardware.Core
{
    public interface ISnapshot
    {
        public DateTimeOffset Timestamp { get; }
    }
}
