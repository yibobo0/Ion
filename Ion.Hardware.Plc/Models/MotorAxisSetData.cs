using System;
using System.Collections.Generic;
using System.Text;

namespace Ion.Hardware.Plc.Models
{
    public record class MotorAxisSetData
    {
        public double SetOverride { get; init; }
        public double SetAbsPos { get; init; }
        public double SetRelatvDistance { get; init; }
    }
}
