using System.Buffers.Binary;
using System.Text;
using Ion.Hardware.Plc.Beckhoff;
using Ion.Hardware.Plc.Models;

namespace Ion.Core.Tests;

public sealed class BeckhoffSnapshotDecoderTests
{
    [Fact]
    public void IOReadsSignedTemperaturesFollowedImmediatelyBySingleByteFlags()
    {
        var payload = new byte[46];
        byte[] temperatures = [0xD4, 0xFE, 0x34, 0x12]; // -300 and 4660.
        temperatures.CopyTo(payload, 0);
        payload[4] = 1;
        payload[19] = 0xFF;
        payload[32] = 1;
        payload[44] = 1;
        payload[45] = 0x80;

        var expected = new IOData
        {
            ActualTemperature = -300,
            SetTemperature = 4660,
            RightElevatorBrake = true,
            RightRobotArmOrigin = true,
            LeftCassetteSignal = true,
            EmergencyStop = true,
            ScanMotorCheckSafer = true
        };
        Assert.Equal(expected, BeckhoffSnapshotDecoder.DecodeIO(payload));
    }

    [Fact]
    public void InterlocksPreserveTheLeftAndRightStationPermissionsAndLastFlag()
    {
        var payload = new byte[23];
        payload[0] = 0xFF;
        payload[1] = 1;
        payload[8] = 1;
        payload[9] = 1;
        payload[16] = 1;
        payload[20] = 1;
        payload[22] = 1;

        var expected = new InterlockData
        {
            MotionInitialized = true,
            AllowLeftRobotGetWaferFromLeftElevator = true,
            AllowLeftRobotPutWaferToLeftCooling = true,
            AllowRightRobotGetWaferFromRightElevator = true,
            AllowRightRobotPutWaferToRightCooling = true,
            AllowRightElevatorMove = true,
            AllowTwisting = true
        };
        Assert.Equal(expected, BeckhoffSnapshotDecoder.DecodeInterlocks(payload));
    }

    [Fact]
    public void AxisReadsPackedLittleEndianFieldsThroughTheLastStatusByte()
    {
        var payload = new byte[189];
        Convert.FromHexString("00000000000029C0").CopyTo(payload, 0);  // -12.5
        Convert.FromHexString("000000000000D03F").CopyTo(payload, 72); // 0.25
        Convert.FromHexString("785634F2").CopyTo(payload, 80);
        Convert.FromHexString("EFCDAB89").CopyTo(payload, 116);
        Convert.FromHexString("FEFFFFFF").CopyTo(payload, 120);
        Convert.FromHexString("00000080").CopyTo(payload, 124);
        Convert.FromHexString("04030201").CopyTo(payload, 128);
        Convert.FromHexString("21436587").CopyTo(payload, 136);
        Convert.FromHexString("01F0028003A004B0").CopyTo(payload, 140);
        payload[148] = 0x91;
        payload[149] = 1;
        payload[169] = 0xFF;
        payload[188] = 1;

        var expected = new MotorAxisReadData
        {
            ActualPosition = -12.5,
            UpdateCycleTime = 0.25,
            StateDWord = 0xF2345678,
            OperatingModeDWord = 0x89ABCDEF,
            ModuloActualTurns = -2,
            ModuloSetTurns = int.MinValue,
            CycleCounter = 0x01020304,
            ErrorId = 0x87654321,
            ActiveControlLoopIndex = 0xF001,
            ControlLoopIndex = 0x8002,
            CommandNumber = 0xA003,
            CommandState = 0xB004,
            UpdateTaskIndex = 0x91,
            Error = true,
            Homed = true,
            Coupled = true
        };
        Assert.Equal(expected, BeckhoffSnapshotDecoder.DecodeAxis(payload));
    }

    [Fact]
    public void RobotReadsPositionsStatusFlagsNullTerminatedFeedbackAndJogFlags()
    {
        var payload = new byte[BeckhoffSnapshotDecoder.RobotSize];
        BinaryPrimitives.WriteDoubleLittleEndian(payload.AsSpan(0, 8), 101.25);
        BinaryPrimitives.WriteDoubleLittleEndian(payload.AsSpan(8, 8), -45.5);
        BinaryPrimitives.WriteDoubleLittleEndian(payload.AsSpan(16, 8), 12.75);
        BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(24, 2), 7);
        payload[26] = 1; // RobotComOk
        payload[30] = 1; // RobotInitOk
        payload[31] = 1; // RobotCanOperate
        payload[40] = 1; // AxisZAtOrigin
        BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(41, 2), 14); // PointMoving
        payload[44] = 1; // EmergencyStop
        Encoding.Latin1.GetBytes("MOV_OK\0GARBAGE").CopyTo(payload, 45);
        payload[126] = 1; // ThetaJogCW
        payload[131] = 1; // AxisZJogCCW

        RobotReadData actual = BeckhoffSnapshotDecoder.DecodeRobot(payload);
        Assert.Equal(101.25, actual.ArmPosition);
        Assert.Equal(-45.5, actual.ThetaPosition);
        Assert.Equal(12.75, actual.ZPosition);
        Assert.Equal((short)7, actual.Status);
        Assert.True(actual.RobotComOk);
        Assert.True(actual.RobotInitOk);
        Assert.True(actual.RobotCanOperate);
        Assert.True(actual.AxisZAtOrigin);
        Assert.Equal((short)14, actual.PointMoving);
        Assert.True(actual.EmergencyStop);
        Assert.Equal("MOV_OK", actual.CurrentCommandFeedback);
        Assert.True(actual.ThetaJogCW);
        Assert.True(actual.AxisZJogCCW);
    }

    [Fact]
    public void RobotParametersDecodeSpeedsThirtyPointsAndFiveUpDistances()
    {
        var para = new byte[BeckhoffSnapshotDecoder.RobotParametersSize];
        BinaryPrimitives.WriteDoubleLittleEndian(para.AsSpan(0, 8), 300);   // ArmHS
        BinaryPrimitives.WriteDoubleLittleEndian(para.AsSpan(64, 8), 45);   // ZAcc
        // Point #30 (index 29): Arm row 0 offset = 72 + 29*8, Theta row 1 offset = 72 + (30+29)*8, Z row 2 offset = 72 + (60+29)*8
        BinaryPrimitives.WriteDoubleLittleEndian(para.AsSpan(72 + 29 * 8, 8), 111.5);
        BinaryPrimitives.WriteDoubleLittleEndian(para.AsSpan(72 + 59 * 8, 8), 222.5);
        BinaryPrimitives.WriteDoubleLittleEndian(para.AsSpan(72 + 89 * 8, 8), 333.5);

        var upDist = new byte[BeckhoffSnapshotDecoder.RobotUpDistanceSize];
        BinaryPrimitives.WriteDoubleLittleEndian(upDist.AsSpan(0, 8), 2.5);
        BinaryPrimitives.WriteDoubleLittleEndian(upDist.AsSpan(32, 8), 9.75);

        RobotParametersData actual = BeckhoffSnapshotDecoder.DecodeRobotParameters(para, upDist);
        Assert.Equal(300, actual.ArmHighSpeed);
        Assert.Equal(45, actual.AxisZAcceleration);
        Assert.Equal(30, actual.Points.Count);
        Assert.Equal(new RobotPointPosition(30, 111.5, 222.5, 333.5), actual.Points[29]);
        Assert.Equal(5, actual.PickUpAxisZDistances.Count);
        Assert.Equal(2.5, actual.PickUpAxisZDistances[0]);
        Assert.Equal(9.75, actual.PickUpAxisZDistances[4]);
    }

    [Fact]
    public void EchuckRespectsStructAlignmentPaddingBeforeShortsAndDoubles()
    {
        var payload = new byte[BeckhoffSnapshotDecoder.EchuckSize];
        payload[0] = 1;  // Catched
        payload[10] = 1; // ClampWafer
        payload[11] = 0xAA; // padding byte ignored
        BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(12, 2), 3);   // CRange
        BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(18, 2), 2);   // WaferStatus
        payload[20] = 0xBB; // 4-byte padding ignored
        BinaryPrimitives.WriteDoubleLittleEndian(payload.AsSpan(24, 8), 12.5); // CMonitor
        BinaryPrimitives.WriteDoubleLittleEndian(payload.AsSpan(80, 8), 88.25); // WaferClampedThreshold

        EChuckReadData actual = BeckhoffSnapshotDecoder.DecodeEchuck(payload);
        Assert.True(actual.Catched);
        Assert.True(actual.ClampWafer);
        Assert.Equal((short)3, actual.CRange);
        Assert.Equal((short)2, actual.WaferStatus);
        Assert.Equal(12.5, actual.CMonitor);
        Assert.Equal(88.25, actual.WaferClampedThreshold);
    }

    [Fact]
    public void BsgRespectsSingleBytePaddingBeforeDoubleGauges()
    {
        var payload = new byte[BeckhoffSnapshotDecoder.BsgSize];
        payload[0] = 1;  // Idle
        payload[14] = 1; // FluorineLeak
        payload[15] = 0xCC; // padding byte ignored
        BinaryPrimitives.WriteDoubleLittleEndian(payload.AsSpan(16, 8), 1.5);  // PumpGaugeValue
        BinaryPrimitives.WriteDoubleLittleEndian(payload.AsSpan(48, 8), 15.25); // TankRecipeValue

        BSGReadData actual = BeckhoffSnapshotDecoder.DecodeBsg(payload);
        Assert.True(actual.Idle);
        Assert.True(actual.FluorineLeak);
        Assert.Equal(1.5, actual.PumpGaugeValue);
        Assert.Equal(15.25, actual.TankRecipeValue);
    }

    [Fact]
    public void FsmReadsErrorIdAndThreeStatusFlags()
    {
        var payload = new byte[BeckhoffSnapshotDecoder.FsmSize];
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(0, 4), 4096);
        payload[4] = 0;
        payload[5] = 0;
        payload[6] = 1;

        var expected = new MotionFsmData { ErrorId = 4096, Running = false, EndOk = false, EndError = true };
        Assert.Equal(expected, BeckhoffSnapshotDecoder.DecodeFsm(payload));
    }

    [Fact]
    public void IncompleteBlocksAreRejectedEvenWhenOnlyTheLastFlagIsMissing()
    {
        Assert.Throws<InvalidDataException>(() => BeckhoffSnapshotDecoder.DecodeIO(new byte[45]));
        Assert.Throws<InvalidDataException>(() => BeckhoffSnapshotDecoder.DecodeInterlocks(new byte[22]));
        Assert.Throws<InvalidDataException>(() => BeckhoffSnapshotDecoder.DecodeAxis(new byte[188]));
        Assert.Throws<InvalidDataException>(() => BeckhoffSnapshotDecoder.DecodeRobot(new byte[135]));
        Assert.Throws<InvalidDataException>(() => BeckhoffSnapshotDecoder.DecodeRobotParameters(new byte[791], new byte[40]));
        Assert.Throws<InvalidDataException>(() => BeckhoffSnapshotDecoder.DecodeRobotParameters(new byte[792], new byte[39]));
        Assert.Throws<InvalidDataException>(() => BeckhoffSnapshotDecoder.DecodeEchuck(new byte[87]));
        Assert.Throws<InvalidDataException>(() => BeckhoffSnapshotDecoder.DecodeBsg(new byte[55]));
        Assert.Throws<InvalidDataException>(() => BeckhoffSnapshotDecoder.DecodeFsm(new byte[6]));
    }
}
