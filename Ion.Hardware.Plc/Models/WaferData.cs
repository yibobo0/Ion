
namespace Ion.Hardware.Plc.Models
{
    public record class WaferData
    {
        public bool IfNeedTransfer { get; init; }
        
        public bool ImplantFail { get; init; }
        
        public bool IfImplanted { get; init; }
        
        public bool IfFromLElevator { get; init; }
        
        public bool IfTwisted { get; init; }
        
        public bool IfHeated { get; init; }

        public bool IfCooledDown { get; init; }
        
        public short WaferNumber { get; init; }
        
        public short WaferType { get; init; }
        
        public long SetDose { get; init; }
        
        public long TotalDose { get; init; }
        
        public double TwistAngle { get; init; }
        
        public double RotateOffsetAngle { get; init; }
        
        public double TiltOffsetAngle { get; init; }
        
        public short WaferID { get; init; }
        
        public string BoxID { get; init; } = string.Empty;
        
        public string ID { get; init; } = string.Empty;
        
        public string RecipeID { get; init; } = string.Empty;

    }
}
