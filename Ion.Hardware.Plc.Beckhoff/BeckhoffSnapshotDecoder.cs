using System.Buffers.Binary;
using System.Text;
using Ion.Hardware.Plc.Models;

namespace Ion.Hardware.Plc.Beckhoff;

internal static class BeckhoffSnapshotDecoder
{
    internal const int IOSize = 46;
    internal const int InterlockSize = 23;
    internal const int AxisSize = 189;
    internal const int RobotSize = 136;
    internal const int RobotParametersSize = 792;
    internal const int RobotUpDistanceSize = 40;
    internal const int EchuckSize = 88;
    internal const int BsgSize = 56;
    internal const int FsmSize = 7;
    internal const int PlcStringSize = 81;

    private const int RobotPointCount = 30;
    private const int RobotUpDistanceCount = 5;

    internal static IOData DecodeIO(ReadOnlySpan<byte> data)
    {
        EnsureLength(data, IOSize, nameof(IOData));
        int offset = 0;

        short actualTemperature = ReadInt16(data, ref offset);
        short setTemperature = ReadInt16(data, ref offset);

        return new IOData
        {
            ActualTemperature = actualTemperature,
            SetTemperature = setTemperature,
            RightElevatorBrake = ReadBool(data, ref offset),
            LeftElevatorBrake = ReadBool(data, ref offset),
            RightElevatorMinLimit = ReadBool(data, ref offset),
            RightElevatorMaxLimit = ReadBool(data, ref offset),
            LeftElevatorMinLimit = ReadBool(data, ref offset),
            LeftElevatorMaxLimit = ReadBool(data, ref offset),
            LeftRobotEnable = ReadBool(data, ref offset),
            RightRobotEnable = ReadBool(data, ref offset),
            LeftRobotPower = ReadBool(data, ref offset),
            LeftRobotArmOrigin = ReadBool(data, ref offset),
            LeftRobotOrigin = ReadBool(data, ref offset),
            LeftRobotError = ReadBool(data, ref offset),
            LeftRobotReady = ReadBool(data, ref offset),
            LeftRobotBusy = ReadBool(data, ref offset),
            RightRobotPower = ReadBool(data, ref offset),
            RightRobotArmOrigin = ReadBool(data, ref offset),
            RightRobotOrigin = ReadBool(data, ref offset),
            RightRobotError = ReadBool(data, ref offset),
            RightRobotReady = ReadBool(data, ref offset),
            RightRobotBusy = ReadBool(data, ref offset),
            LeftRobotCheckIn = ReadBool(data, ref offset),
            RightRobotCheckIn = ReadBool(data, ref offset),
            LeftRobotCheckOutTarget = ReadBool(data, ref offset),
            RightRobotCheckOutTarget = ReadBool(data, ref offset),
            LeftWaferOut1 = ReadBool(data, ref offset),
            LeftWaferOut2 = ReadBool(data, ref offset),
            RightWaferOut1 = ReadBool(data, ref offset),
            RightWaferOut2 = ReadBool(data, ref offset),
            LeftCassetteSignal = ReadBool(data, ref offset),
            RightCassetteSignal = ReadBool(data, ref offset),
            LeftMapSignal = ReadBool(data, ref offset),
            RightMapSignal = ReadBool(data, ref offset),
            RotateMotorCalibrationCam = ReadBool(data, ref offset),
            TiltMotorCalibrationCam = ReadBool(data, ref offset),
            LiftMotorCalibrationCam = ReadBool(data, ref offset),
            PinMotorCalibrationCam = ReadBool(data, ref offset),
            PinMotorMax = ReadBool(data, ref offset),
            PressMotorCalibrationCam = ReadBool(data, ref offset),
            LeftRobotClearError = ReadBool(data, ref offset),
            RightRobotClearError = ReadBool(data, ref offset),
            EmergencyStop = ReadBool(data, ref offset),
            ScanMotorCheckSafer = ReadBool(data, ref offset),
        };
    }

    internal static InterlockData DecodeInterlocks(ReadOnlySpan<byte> data)
    {
        EnsureLength(data, InterlockSize, nameof(InterlockData));
        int offset = 0;

        return new InterlockData
        {
            MotionInitialized = ReadBool(data, ref offset),
            AllowLeftRobotGetWaferFromLeftElevator = ReadBool(data, ref offset),
            AllowLeftRobotPutWaferToLeftElevator = ReadBool(data, ref offset),
            AllowLeftRobotGetWaferFromTwistor = ReadBool(data, ref offset),
            AllowLeftRobotPutWaferToTwistor = ReadBool(data, ref offset),
            AllowLeftRobotGetWaferFromTarget = ReadBool(data, ref offset),
            AllowLeftRobotPutWaferToTarget = ReadBool(data, ref offset),
            AllowLeftRobotGetWaferFromLeftCooling = ReadBool(data, ref offset),
            AllowLeftRobotPutWaferToLeftCooling = ReadBool(data, ref offset),
            AllowRightRobotGetWaferFromRightElevator = ReadBool(data, ref offset),
            AllowRightRobotPutWaferToRightElevator = ReadBool(data, ref offset),
            AllowRightRobotGetWaferFromTwistor = ReadBool(data, ref offset),
            AllowRightRobotPutWaferToTwistor = ReadBool(data, ref offset),
            AllowRightRobotGetWaferFromTarget = ReadBool(data, ref offset),
            AllowRightRobotPutWaferToTarget = ReadBool(data, ref offset),
            AllowRightRobotGetWaferFromRightCooling = ReadBool(data, ref offset),
            AllowRightRobotPutWaferToRightCooling = ReadBool(data, ref offset),
            AllowLeftMap = ReadBool(data, ref offset),
            AllowRightMap = ReadBool(data, ref offset),
            AllowLeftElevatorMove = ReadBool(data, ref offset),
            AllowRightElevatorMove = ReadBool(data, ref offset),
            CanAutoTransport = ReadBool(data, ref offset),
            AllowTwisting = ReadBool(data, ref offset),
        };
    }

    internal static MotorAxisReadData DecodeAxis(ReadOnlySpan<byte> data)
    {
        EnsureLength(data, AxisSize, nameof(MotorAxisReadData));
        int offset = 0;

        return new MotorAxisReadData
        {
            ActualPosition = ReadDouble(data, ref offset),
            ModuloActualPosition = ReadDouble(data, ref offset),
            ActualVelocity = ReadDouble(data, ref offset),
            PositionDifference = ReadDouble(data, ref offset),
            SetPosition = ReadDouble(data, ref offset),
            SetVelocity = ReadDouble(data, ref offset),
            SetAcceleration = ReadDouble(data, ref offset),
            TargetPosition = ReadDouble(data, ref offset),
            ModuloSetPosition = ReadDouble(data, ref offset),
            UpdateCycleTime = ReadDouble(data, ref offset),
            StateDWord = ReadUInt32(data, ref offset),
            ErrorCode = ReadUInt32(data, ref offset),
            AxisState = ReadUInt32(data, ref offset),
            AxisModeConfirmation = ReadUInt32(data, ref offset),
            HomingState = ReadUInt32(data, ref offset),
            CoupleState = ReadUInt32(data, ref offset),
            SvbEntries = ReadUInt32(data, ref offset),
            SafEntries = ReadUInt32(data, ref offset),
            AxisId = ReadUInt32(data, ref offset),
            OperatingModeDWord = ReadUInt32(data, ref offset),
            ModuloActualTurns = ReadInt32(data, ref offset),
            ModuloSetTurns = ReadInt32(data, ref offset),
            CycleCounter = ReadUInt32(data, ref offset),
            NcCycleCounter = ReadUInt32(data, ref offset),
            ErrorId = ReadUInt32(data, ref offset),
            ActiveControlLoopIndex = ReadUInt16(data, ref offset),
            ControlLoopIndex = ReadUInt16(data, ref offset),
            CommandNumber = ReadUInt16(data, ref offset),
            CommandState = ReadUInt16(data, ref offset),
            UpdateTaskIndex = ReadByte(data, ref offset),
            Error = ReadBool(data, ref offset),
            ErrorStop = ReadBool(data, ref offset),
            Disabled = ReadBool(data, ref offset),
            Stopping = ReadBool(data, ref offset),
            StandStill = ReadBool(data, ref offset),
            DiscreteMotion = ReadBool(data, ref offset),
            ContinuousMotion = ReadBool(data, ref offset),
            SynchronizedMotion = ReadBool(data, ref offset),
            Homing = ReadBool(data, ref offset),
            ConstantVelocity = ReadBool(data, ref offset),
            Accelerating = ReadBool(data, ref offset),
            Decelerating = ReadBool(data, ref offset),
            Operational = ReadBool(data, ref offset),
            ControlLoopClosed = ReadBool(data, ref offset),
            HasJob = ReadBool(data, ref offset),
            HasBeenStopped = ReadBool(data, ref offset),
            NewTargetPosition = ReadBool(data, ref offset),
            InPositionArea = ReadBool(data, ref offset),
            InTargetPosition = ReadBool(data, ref offset),
            Protected = ReadBool(data, ref offset),
            Homed = ReadBool(data, ref offset),
            HomingBusy = ReadBool(data, ref offset),
            MotionCommandsLocked = ReadBool(data, ref offset),
            SoftLimitMinExceeded = ReadBool(data, ref offset),
            SoftLimitMaxExceeded = ReadBool(data, ref offset),
            Moving = ReadBool(data, ref offset),
            PositiveDirection = ReadBool(data, ref offset),
            NegativeDirection = ReadBool(data, ref offset),
            NotMoving = ReadBool(data, ref offset),
            Compensating = ReadBool(data, ref offset),
            ExternalSetpointGeneratorEnabled = ReadBool(data, ref offset),
            ExternalLatchValid = ReadBool(data, ref offset),
            CamDataQueued = ReadBool(data, ref offset),
            CamTableQueued = ReadBool(data, ref offset),
            CamScalingPending = ReadBool(data, ref offset),
            CommandBuffered = ReadBool(data, ref offset),
            PointToPointMode = ReadBool(data, ref offset),
            DriveDeviceError = ReadBool(data, ref offset),
            IoDataInvalid = ReadBool(data, ref offset),
            Coupled = ReadBool(data, ref offset),
        };
    }

    internal static RobotReadData DecodeRobot(ReadOnlySpan<byte> data)
    {
        EnsureLength(data, RobotSize, nameof(RobotReadData));
        int offset = 0;

        double armPosition = ReadDouble(data, ref offset);
        double thetaPosition = ReadDouble(data, ref offset);
        double zPosition = ReadDouble(data, ref offset);
        short status = ReadInt16(data, ref offset);

        bool robotComOk = ReadBool(data, ref offset);
        bool armOriginSearchOk = ReadBool(data, ref offset);
        bool thetaOriginSearchOk = ReadBool(data, ref offset);
        bool zOriginSearchOk = ReadBool(data, ref offset);
        bool robotInitOk = ReadBool(data, ref offset);
        bool robotCanOperate = ReadBool(data, ref offset);
        bool armOriginSearching = ReadBool(data, ref offset);
        bool thetaOriginSearching = ReadBool(data, ref offset);
        bool axisZOriginSearching = ReadBool(data, ref offset);
        bool armOriginReturning = ReadBool(data, ref offset);
        bool thetaOriginReturning = ReadBool(data, ref offset);
        bool zOriginReturning = ReadBool(data, ref offset);
        bool armAtOrigin = ReadBool(data, ref offset);
        bool thetaAtOrigin = ReadBool(data, ref offset);
        bool axisZAtOrigin = ReadBool(data, ref offset);

        short pointMoving = ReadInt16(data, ref offset);
        bool operationStopping = ReadBool(data, ref offset);
        bool emergencyStop = ReadBool(data, ref offset);

        string feedback = DecodePlcAnsiString(data.Slice(offset, PlcStringSize));
        offset += PlcStringSize;

        return new RobotReadData
        {
            ArmPosition = armPosition,
            ThetaPosition = thetaPosition,
            ZPosition = zPosition,
            Status = status,
            RobotComOk = robotComOk,
            ArmOriginSearchOk = armOriginSearchOk,
            ThetaOriginSearchOk = thetaOriginSearchOk,
            ZOriginSearchOk = zOriginSearchOk,
            RobotInitOk = robotInitOk,
            RobotCanOperate = robotCanOperate,
            ArmOriginSearching = armOriginSearching,
            ThetaOriginSearching = thetaOriginSearching,
            AxisZOriginSearching = axisZOriginSearching,
            ArmOriginReturning = armOriginReturning,
            ThetaOriginReturning = thetaOriginReturning,
            ZOriginReturning = zOriginReturning,
            ArmAtOrigin = armAtOrigin,
            ThetaAtOrigin = thetaAtOrigin,
            AxisZAtOrigin = axisZAtOrigin,
            PointMoving = pointMoving,
            OperationStopping = operationStopping,
            EmergencyStop = emergencyStop,
            CurrentCommandFeedback = feedback,
            ThetaJogCW = ReadBool(data, ref offset),
            ThetaJogCCW = ReadBool(data, ref offset),
            ArmJogCW = ReadBool(data, ref offset),
            ArmJogCCW = ReadBool(data, ref offset),
            AxisZJogCW = ReadBool(data, ref offset),
            AxisZJogCCW = ReadBool(data, ref offset),
        };
    }

    internal static RobotParametersData DecodeRobotParameters(
        ReadOnlySpan<byte> paraData,
        ReadOnlySpan<byte> upDistanceData)
    {
        EnsureLength(paraData, RobotParametersSize, nameof(RobotParametersData));
        EnsureLength(upDistanceData, RobotUpDistanceSize, "RobotUpDistance");

        int offset = 0;
        double armHs = ReadDouble(paraData, ref offset);
        double armLs = ReadDouble(paraData, ref offset);
        double armG = ReadDouble(paraData, ref offset);
        double thetaHs = ReadDouble(paraData, ref offset);
        double thetaLs = ReadDouble(paraData, ref offset);
        double thetaG = ReadDouble(paraData, ref offset);
        double zHs = ReadDouble(paraData, ref offset);
        double zLs = ReadDouble(paraData, ref offset);
        double zG = ReadDouble(paraData, ref offset);

        var armPoints = new double[RobotPointCount];
        var thetaPoints = new double[RobotPointCount];
        var zPoints = new double[RobotPointCount];

        for (int i = 0; i < RobotPointCount; i++)
            armPoints[i] = ReadDouble(paraData, ref offset);
        for (int i = 0; i < RobotPointCount; i++)
            thetaPoints[i] = ReadDouble(paraData, ref offset);
        for (int i = 0; i < RobotPointCount; i++)
            zPoints[i] = ReadDouble(paraData, ref offset);

        var points = new RobotPointPosition[RobotPointCount];
        for (int i = 0; i < RobotPointCount; i++)
            points[i] = new RobotPointPosition(i + 1, armPoints[i], thetaPoints[i], zPoints[i]);

        int distOffset = 0;
        var upDistances = new double[RobotUpDistanceCount];
        for (int i = 0; i < RobotUpDistanceCount; i++)
            upDistances[i] = ReadDouble(upDistanceData, ref distOffset);

        return new RobotParametersData
        {
            ArmHighSpeed = armHs,
            ArmLowSpeed = armLs,
            ArmAcceleration = armG,
            ThetaHighSpeed = thetaHs,
            ThetaLowSpeed = thetaLs,
            ThetaAcceleration = thetaG,
            AxisZHighSpeed = zHs,
            AxisZLowSpeed = zLs,
            AxisZAcceleration = zG,
            Points = points,
            PickUpAxisZDistances = upDistances,
        };
    }

    internal static EChuckReadData DecodeEchuck(ReadOnlySpan<byte> data)
    {
        EnsureLength(data, EchuckSize, nameof(EChuckReadData));
        int offset = 0;

        bool catched = ReadBool(data, ref offset);
        bool released = ReadBool(data, ref offset);
        bool error = ReadBool(data, ref offset);
        bool ready = ReadBool(data, ref offset);
        bool offsetEnabled = ReadBool(data, ref offset);
        bool offsetSourceInternal = ReadBool(data, ref offset);
        bool offsetPolarityPositive = ReadBool(data, ref offset);
        bool amplitudeSourceInternal = ReadBool(data, ref offset);
        bool polaritySwitchEnabled = ReadBool(data, ref offset);
        bool operatingMode = ReadBool(data, ref offset);
        bool clampWafer = ReadBool(data, ref offset);

        // 11 个 bool 之后有 1 字节对齐填充（INT 2 字节对齐）。
        offset = 12;
        short cRange = ReadInt16(data, ref offset);
        short offsetValue = ReadInt16(data, ref offset);
        short amplitudeValue = ReadInt16(data, ref offset);
        short waferStatus = ReadInt16(data, ref offset);

        // 4 个 short（偏移 12..19）之后有 4 字节对齐填充（LREAL 8 字节对齐）。
        offset = 24;
        return new EChuckReadData
        {
            Catched = catched,
            Released = released,
            Error = error,
            Ready = ready,
            OffsetEnabled = offsetEnabled,
            OffsetSourceInternal = offsetSourceInternal,
            OffsetPolarityPositive = offsetPolarityPositive,
            AmplitudeSourceInternal = amplitudeSourceInternal,
            PolaritySwitchEnabled = polaritySwitchEnabled,
            OperatingMode = operatingMode,
            ClampWafer = clampWafer,
            CRange = cRange,
            OffsetValue = offsetValue,
            AmplitudeValue = amplitudeValue,
            WaferStatus = waferStatus,
            CMonitor = ReadDouble(data, ref offset),
            PhaseAVoltage = ReadDouble(data, ref offset),
            PhaseBVoltage = ReadDouble(data, ref offset),
            PhaseACurrent = ReadDouble(data, ref offset),
            PhaseBCurrent = ReadDouble(data, ref offset),
            OverCurrent = ReadDouble(data, ref offset),
            WaferPresentThreshold = ReadDouble(data, ref offset),
            WaferClampedThreshold = ReadDouble(data, ref offset),
        };
    }

    internal static BSGReadData DecodeBsg(ReadOnlySpan<byte> data)
    {
        EnsureLength(data, BsgSize, nameof(BSGReadData));
        int offset = 0;

        bool idle = ReadBool(data, ref offset);
        bool error = ReadBool(data, ref offset);
        bool prepared = ReadBool(data, ref offset);
        bool opened = ReadBool(data, ref offset);
        bool preparing = ReadBool(data, ref offset);
        bool opening = ReadBool(data, ref offset);
        bool closing = ReadBool(data, ref offset);
        bool pumpRunning = ReadBool(data, ref offset);
        bool pumpError = ReadBool(data, ref offset);
        bool pumpNormal = ReadBool(data, ref offset);
        bool tankVentValveOpened = ReadBool(data, ref offset);
        bool tankPumpValveOpened = ReadBool(data, ref offset);
        bool coolingValveOpened = ReadBool(data, ref offset);
        bool coolingLineValveOpened = ReadBool(data, ref offset);
        bool fluorineLeak = ReadBool(data, ref offset);

        // 15 个 bool 之后有 1 字节对齐填充（LREAL 8 字节对齐）。
        offset = 16;
        return new BSGReadData
        {
            Idle = idle,
            Error = error,
            Prepared = prepared,
            Opened = opened,
            Preparing = preparing,
            Opening = opening,
            Closing = closing,
            PumpRunning = pumpRunning,
            PumpError = pumpError,
            PumpNormal = pumpNormal,
            TankVentValveOpened = tankVentValveOpened,
            TankPumpValveOpened = tankPumpValveOpened,
            CoolingValveOpened = coolingValveOpened,
            CoolingLineValveOpened = coolingLineValveOpened,
            FluorineLeak = fluorineLeak,
            PumpGaugeValue = ReadDouble(data, ref offset),
            TankGaugeValue = ReadDouble(data, ref offset),
            CoolingLineGaugeValue = ReadDouble(data, ref offset),
            FluorineFlowmeterValue = ReadDouble(data, ref offset),
            TankRecipeValue = ReadDouble(data, ref offset),
        };
    }

    internal static MotionFsmData DecodeFsm(ReadOnlySpan<byte> data)
    {
        EnsureLength(data, FsmSize, nameof(MotionFsmData));
        int offset = 0;

        return new MotionFsmData
        {
            ErrorId = ReadInt32(data, ref offset),
            Running = ReadBool(data, ref offset),
            EndOk = ReadBool(data, ref offset),
            EndError = ReadBool(data, ref offset),
        };
    }

    internal static string DecodePlcAnsiString(ReadOnlySpan<byte> data)
    {
        int nullIndex = data.IndexOf((byte)0);
        ReadOnlySpan<byte> slice = nullIndex >= 0 ? data[..nullIndex] : data;
        return slice.IsEmpty ? string.Empty : Encoding.Latin1.GetString(slice);
    }

    private static void EnsureLength(ReadOnlySpan<byte> data, int expected, string name)
    {
        if (data.Length != expected)
            throw new InvalidDataException($"{name} 字节长度不匹配：期望 {expected}，实际 {data.Length}。");
    }

    private static short ReadInt16(ReadOnlySpan<byte> data, ref int offset)
    {
        short value = BinaryPrimitives.ReadInt16LittleEndian(data.Slice(offset, sizeof(short)));
        offset += sizeof(short);
        return value;
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> data, ref int offset)
    {
        ushort value = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(offset, sizeof(ushort)));
        offset += sizeof(ushort);
        return value;
    }

    private static int ReadInt32(ReadOnlySpan<byte> data, ref int offset)
    {
        int value = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(offset, sizeof(int)));
        offset += sizeof(int);
        return value;
    }

    private static uint ReadUInt32(ReadOnlySpan<byte> data, ref int offset)
    {
        uint value = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(offset, sizeof(uint)));
        offset += sizeof(uint);
        return value;
    }

    private static double ReadDouble(ReadOnlySpan<byte> data, ref int offset)
    {
        double value = BinaryPrimitives.ReadDoubleLittleEndian(data.Slice(offset, sizeof(double)));
        offset += sizeof(double);
        return value;
    }

    private static byte ReadByte(ReadOnlySpan<byte> data, ref int offset)
    {
        byte value = data[offset];
        offset += 1;
        return value;
    }

    private static bool ReadBool(ReadOnlySpan<byte> data, ref int offset)
    {
        bool value = data[offset] != 0;
        offset += 1;
        return value;
    }
}
