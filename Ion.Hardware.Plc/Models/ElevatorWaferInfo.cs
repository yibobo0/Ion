using System;
using System.Collections.Generic;
using System.Text;

namespace Ion.Hardware.Plc.Models
{
    public record class ElevatorWaferInfo
    {
        public int Number { get; init; }

        
        public bool Exist { get; init; }
        public string Name { get; init; } = string.Empty;

        public WaferData WaferData { get; init; } = new();
        public short MapInfo { get; init; }
        public bool IsAllowSelected { get; init; }
    }
}
