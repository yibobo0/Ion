namespace Ion.Hardware.Plc.Beckhoff;

/// <summary>Beckhoff TwinCAT PLC 全量 ADS 符号表（数据驱动配置，集中管理所有子部件符号名）。</summary>
internal static class BeckhoffSymbolMap
{
    internal const string IOState = ".stIOState_s";
    internal const string InterlockState = ".stInterLockData_s";
    internal const string ConnectHeart = ".iConnectHeart";
    internal const string ConnectedToggle = ".bIfConnected_cs";
    internal const string ResetError = ".bResetError_c";

    internal const string StartTransfer = ".bStartTransfer";
    internal const string StopTransfer = ".bStopTransfer";
    internal const string IfUseLeftElevator = ".bIfUseLeftElevator_c";
    internal const string StartLeftTransfer = ".bStartLeftTransfer_c";
    internal const string StopLeftTransfer = ".bStopLeftTransfer_c";
    internal const string StartRightTransfer = ".bStartRightTransfer_c";
    internal const string StopRightTransfer = ".bStopRightTransfer_c";
    internal const string StartSingleLeftTransfer = ".bStartSingleLeftTransfer_c";
    internal const string StopSingleLeftTransfer = ".bStopSingleLeftTransfer_c";
    internal const string StartSingleRightTransfer = ".bStartSingleRightTransfer_c";
    internal const string StopSingleRightTransfer = ".bStopSingleRightTransfer_c";

    internal const string LeftWaferNumber = ".iLWaferNumber_c";
    internal const string RightWaferNumber = ".iRWaferNumber_c";
    internal const string LeftCassetteType = ".iLeftCassetteType_c";
    internal const string RightCassetteType = ".iRightCassetteType_c";
    internal const string NeedPreHeat = ".bNeedPreHeat_cs";

    internal const string WaferTwistFsmState = ".stWaferTwist_FsmState_s";
    internal const string StartWaferTwist = ".bStartWaferTwist_c";
    internal const string StopWaferTwist = ".bStopWaferTwist_c";
    internal const string WaferTwistFromLeft = ".bWaferTwistFromL_c";
    internal const string TwistAngle = ".lrTwistAngle_c";

    internal const string LeftMapFsmState = ".stLeftMap_FsmState_s";
    internal const string StartLeftMap = ".bStartLeftMap_c";
    internal const string StopLeftMap = ".bStopLeftMap_c";
    internal const string RightMapFsmState = ".stRightMap_FsmState_s";
    internal const string StartRightMap = ".bStartRightMap_c";
    internal const string StopRightMap = ".bStopRightMap_c";

    internal const string MotorVelocityArrayPrefix = ".arrMotorVelo_cs";

    internal static readonly PlcAxisId[] AllAxes = Enum.GetValues<PlcAxisId>();
    internal static readonly RobotSide[] AllRobots = Enum.GetValues<RobotSide>();
    internal static readonly EchuckId[] AllEchucks = Enum.GetValues<EchuckId>();
    internal static readonly TransferRoute[] AllTransferRoutes = Enum.GetValues<TransferRoute>();

    internal static readonly IReadOnlyDictionary<PlcAxisId, AxisSymbolProfile> Axes =
        new Dictionary<PlcAxisId, AxisSymbolProfile>
        {
            [PlcAxisId.LeftElevator] = AxisSymbolProfile.Create("LElevatorMotor", "LElevator", velocityIndex: 1),
            [PlcAxisId.RightElevator] = AxisSymbolProfile.Create("RElevatorMotor", "RElevator", velocityIndex: 2),
            [PlcAxisId.OrientLift] = AxisSymbolProfile.Create("LiftMotor", "Lift", velocityIndex: 3),
            [PlcAxisId.OrientTwist] = AxisSymbolProfile.Create("TwistMotor", "Twist", velocityIndex: 4),
            [PlcAxisId.TargetRotate] = AxisSymbolProfile.Create("RotateMotor", "Rotate", velocityIndex: 5),
            [PlcAxisId.TargetTilt] = AxisSymbolProfile.Create("TiltMotor", "Tilt", velocityIndex: 6),
            [PlcAxisId.TargetPin] = AxisSymbolProfile.Create("PinMotor", "Pin", velocityIndex: 7),
            [PlcAxisId.TargetPress] = AxisSymbolProfile.Create("PressMotor", "Press", velocityIndex: 8),
            [PlcAxisId.TargetSwitch] = AxisSymbolProfile.Create("SwitchMotor", "Switch", velocityIndex: 9),
            [PlcAxisId.LeftCooling] = AxisSymbolProfile.Create("LeftCoolingMotor", "LeftCooling", velocityIndex: null),
            [PlcAxisId.RightCooling] = AxisSymbolProfile.Create("RightCoolingMotor", "RightCooling", velocityIndex: null),
        };

    internal static readonly IReadOnlyDictionary<RobotSide, RobotSymbolProfile> Robots =
        new Dictionary<RobotSide, RobotSymbolProfile>
        {
            [RobotSide.Left] = RobotSymbolProfile.Create(shortPrefix: "L", longPrefix: "Left"),
            [RobotSide.Right] = RobotSymbolProfile.Create(shortPrefix: "R", longPrefix: "Right"),
        };

    internal static readonly IReadOnlyDictionary<EchuckId, EchuckSymbolProfile> Echucks =
        new Dictionary<EchuckId, EchuckSymbolProfile>
        {
            [EchuckId.A] = EchuckSymbolProfile.Create("A"),
            [EchuckId.B] = EchuckSymbolProfile.Create("B"),
        };

    internal static readonly BsgSymbolProfile Bsg = new();

    internal static readonly IReadOnlyDictionary<TransferRoute, TransferRouteProfile> TransferRoutes =
        new Dictionary<TransferRoute, TransferRouteProfile>
        {
            [TransferRoute.LeftElevatorToLeftRobot] = TransferRouteProfile.Create("LElevatorToLRobot", requiresWaferSlot: true, isLeftSide: true, requiresPreHeat: false),
            [TransferRoute.LeftRobotToLeftElevator] = TransferRouteProfile.Create("LRobotToLElevator", requiresWaferSlot: true, isLeftSide: true, requiresPreHeat: false),
            [TransferRoute.LeftRobotToLeftCooling] = TransferRouteProfile.Create("LRobotToLeftCooling", requiresWaferSlot: false, isLeftSide: true, requiresPreHeat: false),
            [TransferRoute.LeftCoolingToLeftRobot] = TransferRouteProfile.Create("LeftCoolingToLRobot", requiresWaferSlot: false, isLeftSide: true, requiresPreHeat: false),
            [TransferRoute.LeftRobotToTwistor] = TransferRouteProfile.Create("LRobotToTwistor", requiresWaferSlot: false, isLeftSide: true, requiresPreHeat: false),
            [TransferRoute.TwistorToLeftRobot] = TransferRouteProfile.Create("TwistorToLRobot", requiresWaferSlot: false, isLeftSide: true, requiresPreHeat: false),
            [TransferRoute.LeftRobotToTargetA] = TransferRouteProfile.Create("LRobotToTarget", requiresWaferSlot: false, isLeftSide: true, requiresPreHeat: true),
            [TransferRoute.TargetAToLeftRobot] = TransferRouteProfile.Create("TargetToLRobot", requiresWaferSlot: false, isLeftSide: true, requiresPreHeat: false),
            [TransferRoute.LeftRobotToTargetB] = TransferRouteProfile.Create("LRobotToTarget2", requiresWaferSlot: false, isLeftSide: true, requiresPreHeat: true),
            [TransferRoute.TargetBToLeftRobot] = TransferRouteProfile.Create("TargetToLRobot2", requiresWaferSlot: false, isLeftSide: true, requiresPreHeat: false),
            [TransferRoute.LeftRobotToBuffer] = TransferRouteProfile.Create("LRobotToSpare", requiresWaferSlot: false, isLeftSide: true, requiresPreHeat: false),
            [TransferRoute.BufferToLeftRobot] = TransferRouteProfile.Create("SpareToLRobot", requiresWaferSlot: false, isLeftSide: true, requiresPreHeat: false),

            [TransferRoute.RightElevatorToRightRobot] = TransferRouteProfile.Create("RElevatorToRRobot", requiresWaferSlot: true, isLeftSide: false, requiresPreHeat: false),
            [TransferRoute.RightRobotToRightElevator] = TransferRouteProfile.Create("RRobotToRElevator", requiresWaferSlot: true, isLeftSide: false, requiresPreHeat: false),
            [TransferRoute.RightRobotToRightCooling] = TransferRouteProfile.Create("RRobotToRightCooling", requiresWaferSlot: false, isLeftSide: false, requiresPreHeat: false),
            [TransferRoute.RightCoolingToRightRobot] = TransferRouteProfile.Create("RightCoolingToRRobot", requiresWaferSlot: false, isLeftSide: false, requiresPreHeat: false),
            [TransferRoute.RightRobotToTwistor] = TransferRouteProfile.Create("RRobotToTwistor", requiresWaferSlot: false, isLeftSide: false, requiresPreHeat: false),
            [TransferRoute.TwistorToRightRobot] = TransferRouteProfile.Create("TwistorToRRobot", requiresWaferSlot: false, isLeftSide: false, requiresPreHeat: false),
            [TransferRoute.RightRobotToTargetA] = TransferRouteProfile.Create("RRobotToTarget", requiresWaferSlot: false, isLeftSide: false, requiresPreHeat: true),
            [TransferRoute.TargetAToRightRobot] = TransferRouteProfile.Create("TargetToRRobot", requiresWaferSlot: false, isLeftSide: false, requiresPreHeat: false),
            [TransferRoute.RightRobotToTargetB] = TransferRouteProfile.Create("RRobotToTarget2", requiresWaferSlot: false, isLeftSide: false, requiresPreHeat: true),
            [TransferRoute.TargetBToRightRobot] = TransferRouteProfile.Create("TargetToRRobot2", requiresWaferSlot: false, isLeftSide: false, requiresPreHeat: false),
            [TransferRoute.RightRobotToBuffer] = TransferRouteProfile.Create("RRobotToSpare", requiresWaferSlot: false, isLeftSide: false, requiresPreHeat: false),
            [TransferRoute.BufferToRightRobot] = TransferRouteProfile.Create("SpareToRRobot", requiresWaferSlot: false, isLeftSide: false, requiresPreHeat: false),
        };
}

internal sealed record AxisSymbolProfile(
    string State,
    string Power,
    string Override,
    string Home,
    string AbsPos,
    string MoveAbs,
    string RelatvDistance,
    string MoveRelatv,
    string JogForward,
    string JogBackward,
    string Stop,
    string Reset,
    string InitFsmState,
    string StartInit,
    string StopInit,
    short? VelocityArrayIndex)
{
    internal static AxisSymbolProfile Create(string motorPrefix, string initPrefix, short? velocityIndex) => new(
        State: $".st{motorPrefix}State_s",
        Power: $".bPower_{motorPrefix}_c",
        Override: $".lrOverride_{motorPrefix}_c",
        Home: $".bHome_{motorPrefix}_c",
        AbsPos: $".lrAbsPos_{motorPrefix}_c",
        MoveAbs: $".bMoveAbs_{motorPrefix}_c",
        RelatvDistance: $".lrRelatvDistance_{motorPrefix}_c",
        MoveRelatv: $".bMoveRelatv_{motorPrefix}_c",
        JogForward: $".bJogForward_{motorPrefix}_c",
        JogBackward: $".bJogBackward_{motorPrefix}_c",
        Stop: $".bStop_{motorPrefix}_c",
        Reset: $".bReset_{motorPrefix}_c",
        InitFsmState: $".st{initPrefix}Init_FsmState_s",
        StartInit: $".bStartInit_{motorPrefix}_c",
        StopInit: $".bStopInit_{motorPrefix}_c",
        VelocityArrayIndex: velocityIndex);

    internal string GetVelocityElementSymbol() =>
        VelocityArrayIndex is short index
            ? $"{BeckhoffSymbolMap.MotorVelocityArrayPrefix}[{index}]"
            : throw new NotSupportedException($"该轴未配置 PLC 速度表索引（{State}）。");
}

internal sealed record RobotSymbolProfile(
    string State,
    string Parameters,
    string UpDistanceArray,
    string InitFsmState,
    string StartInit,
    string StopInit,
    string Enable,
    string SearchArmOrigin,
    string SearchThetaOrigin,
    string SearchAxisZOrigin,
    string ReturnArmOrigin,
    string ReturnThetaOrigin,
    string ReturnAxisZOrigin,
    string AbsMoveArmPos,
    string AbsMoveThetaPos,
    string AbsMoveAxisZPos,
    string AbsMoveAxis,
    string AbsMoveTrigger,
    string PointMove,
    string PointSet,
    string PointsArrayPrefix,
    string SavePoints,
    string SaveParameters,
    string QueryParameters,
    string ArmJogCW,
    string ArmJogCCW,
    string ThetaJogCW,
    string ThetaJogCCW,
    string AxisZJogCW,
    string AxisZJogCCW,
    string StopOperation,
    string ClearError,
    string SendCmdTrigger,
    string SendCmdString,
    string ArmHighSpeed,
    string ArmLowSpeed,
    string ArmAcceleration,
    string ThetaHighSpeed,
    string ThetaLowSpeed,
    string ThetaAcceleration,
    string ZHighSpeed,
    string ZLowSpeed,
    string ZAcceleration)
{
    internal static RobotSymbolProfile Create(string shortPrefix, string longPrefix) => new(
        State: $".st{shortPrefix}RobotState_s",
        Parameters: $".st{longPrefix}RobotPara",
        UpDistanceArray: $".arr{shortPrefix}RobotUpDistance_cs",
        InitFsmState: $".st{shortPrefix}RobotInit_FsmState_s",
        StartInit: $".bStartInit_{shortPrefix}Robot_c",
        StopInit: $".bStopInit_{shortPrefix}Robot_c",
        Enable: $".b{shortPrefix}RobotEnable_c",
        SearchArmOrigin: $".b{shortPrefix}RobotSearchArmOrigin_c",
        SearchThetaOrigin: $".b{shortPrefix}RobotSearchThetaOrigin_c",
        SearchAxisZOrigin: $".b{shortPrefix}RobotSearchAxisZOrigin_c",
        ReturnArmOrigin: $".b{shortPrefix}RobotArmReturnOrigin_c",
        ReturnThetaOrigin: $".b{shortPrefix}RobotThetaReturnOrigin_c",
        ReturnAxisZOrigin: $".b{shortPrefix}RobotAxisZReturnOrigin_c",
        AbsMoveArmPos: $".lr{shortPrefix}RobotAbsMoveArmPos_c",
        AbsMoveThetaPos: $".lr{shortPrefix}RobotAbsMoveThetaPos_c",
        AbsMoveAxisZPos: $".lr{shortPrefix}RobotAbsMoveAxisZPos_c",
        AbsMoveAxis: $".i{shortPrefix}RobotAbsMoveAxis_c",
        AbsMoveTrigger: $".b{shortPrefix}RobotAbsoluteMove_c",
        PointMove: $".i{shortPrefix}RobotPointMove_c",
        PointSet: $".i{shortPrefix}RobotPointSet_c",
        PointsArrayPrefix: $".arr{longPrefix}RobotPoints_cs",
        SavePoints: $".b{shortPrefix}RobotSave_c",
        SaveParameters: $".b{shortPrefix}RobotSaveD_c",
        QueryParameters: $".bQuery{shortPrefix}RobotPara",
        ArmJogCW: $".b{shortPrefix}RobotArmJogCW_c",
        ArmJogCCW: $".b{shortPrefix}RobotArmJogCCW_c",
        ThetaJogCW: $".b{shortPrefix}RobotThetaJogCW_c",
        ThetaJogCCW: $".b{shortPrefix}RobotThetaJogCCW_c",
        // 注意 PLC 变量名大小写：AxisZJogCw_c 的 w 为小写。
        AxisZJogCW: $".b{shortPrefix}RobotAxisZJogCw_c",
        AxisZJogCCW: $".b{shortPrefix}RobotAxisZJogCCW_c",
        StopOperation: $".b{shortPrefix}RobotStopOperation_c",
        ClearError: $".b{shortPrefix}RobotClearError_c",
        SendCmdTrigger: $".b{shortPrefix}RobotSendCmd_c",
        SendCmdString: $".str{shortPrefix}RobotSendCmd_c",
        ArmHighSpeed: $".uiSet{shortPrefix}ArmHS_c",
        ArmLowSpeed: $".uiSet{shortPrefix}ArmLS_c",
        ArmAcceleration: $".uiSet{shortPrefix}ArmG_c",
        ThetaHighSpeed: $".uiSet{shortPrefix}ThetaHS_c",
        ThetaLowSpeed: $".uiSet{shortPrefix}ThetaLS_c",
        ThetaAcceleration: $".uiSet{shortPrefix}ThetaG_c",
        ZHighSpeed: $".uiSet{shortPrefix}ZHS_c",
        ZLowSpeed: $".uiSet{shortPrefix}ZLS_c",
        ZAcceleration: $".uiSet{shortPrefix}ZG_c");

    internal string GetPointElementSymbol(int axisIndex, ushort pointNumber) =>
        $"{PointsArrayPrefix}[{axisIndex},{pointNumber}]";

    internal string GetUpDistanceElementSymbol(int stationNumber) =>
        $"{UpDistanceArray}[{stationNumber}]";
}

internal sealed record EchuckSymbolProfile(
    string State,
    string Catch,
    string Release,
    string Reset,
    string ZeroC,
    string ResetZero,
    string OffsetEnable,
    string OffsetDisable,
    string OffsetSourceInternal,
    string OffsetSourceExternal,
    string OffsetPolarityPositive,
    string OffsetPolarityNegative,
    string AmplitudeSourceInternal,
    string AmplitudeSourceExternal,
    string PolaritySwitchEnable,
    string PolaritySwitchDisable,
    string OperatingModeCoul,
    string OperatingModeJR,
    string CRange,
    string OffsetValue,
    string AmplitudeValue,
    string OverCurrentThreshold,
    string WaferPresentThreshold,
    string WaferClampedThreshold,
    string CatchedDelayTime,
    string ReleasedDelayTime,
    string CatchedVoltageThreshold,
    string ReleasedVoltageThreshold)
{
    internal static EchuckSymbolProfile Create(string suffix) => new(
        State: $".stEChuck{suffix}State_s",
        Catch: $".bEChuck{suffix}Catch_c",
        Release: $".bEChuck{suffix}Release_c",
        Reset: $".bEChuck{suffix}Reset_c",
        ZeroC: $".bSetEChuck{suffix}ZeroC_c",
        ResetZero: $".bSetEChuck{suffix}ResetZero_c",
        OffsetEnable: $".bSetEChuck{suffix}OffsetEnable_c",
        OffsetDisable: $".bSetEChuck{suffix}OffsetDisable_c",
        // 保留 PLC 原有拼写：Soure。
        OffsetSourceInternal: $".bSetEChuck{suffix}OffsetSoureInt_c",
        OffsetSourceExternal: $".bSetEChuck{suffix}OffsetSoureExt_c",
        OffsetPolarityPositive: $".bSetEChuck{suffix}OffsetPolarityPos_c",
        OffsetPolarityNegative: $".bSetEChuck{suffix}OffsetPolarityNeg_c",
        AmplitudeSourceInternal: $".bSetEChuck{suffix}AmplitudeSourceInt_c",
        AmplitudeSourceExternal: $".bSetEChuck{suffix}AmplitudeSourceExt_c",
        PolaritySwitchEnable: $".bSetEChuck{suffix}PolaritySwitchEnable_c",
        PolaritySwitchDisable: $".bSetEChuck{suffix}PolaritySwitchDisable_c",
        OperatingModeCoul: $".bSetEChuck{suffix}OperatingModeCoul_c",
        OperatingModeJR: $".bSetEChuck{suffix}OperatingModeJR_c",
        CRange: $".iSetEChuck{suffix}CRange_c",
        OffsetValue: $".iSetEChuck{suffix}OffsetValue_c",
        AmplitudeValue: $".iSetEChuck{suffix}AmplitudeValue_c",
        OverCurrentThreshold: $".lrSetEChuck{suffix}OverCurrentThreshold",
        WaferPresentThreshold: $".lrSetEChuck{suffix}WaferPresentThreshold",
        WaferClampedThreshold: $".lrSetEChuck{suffix}WaferClampedThreshold",
        // 保留 PLC 原有大小写：Echuck（小写 c）。
        CatchedDelayTime: $".lrEchuck{suffix}CatchedDelayTime",
        ReleasedDelayTime: $".lrEchuck{suffix}ReleasedDelayTime",
        CatchedVoltageThreshold: $".lrEChuck{suffix}CatchedVoltageThreshold",
        ReleasedVoltageThreshold: $".lrEChuck{suffix}ReleasedVoltageThreshold");
}

internal sealed class BsgSymbolProfile
{
    internal string State => ".stBSGState_s";
    internal string Prepare => ".bBSGPrepare_c";
    internal string Open => ".bBSGOpen_c";
    internal string Close => ".bBSGClose_c";
    internal string Stop => ".bBSGStop_c";
    internal string Reset => ".bBSGReset_c";
    internal string PumpRun => ".bBSGPumpRun_c";
    internal string PumpStop => ".bBSGPumpStop_c";
    internal string PumpValveOpen => ".bBSGPumpValveOpen_c";
    internal string PumpValveClose => ".bBSGPumpValveClose_c";
    internal string VentValveOpen => ".bBSGVentValveOpen_c";
    internal string VentValveClose => ".bBSGVentValveClose_c";
    internal string CoolingValveOpen => ".bBSGCoolingValveOpen_c";
    internal string CoolingValveClose => ".bBSGCoolingValveClose_c";
    internal string CoolingLineValveOpen => ".bBSGCoolingLineValveOpen_c";
    // 保留 PLC 原有大小写：CLose（大写 L）。
    internal string CoolingLineValveClose => ".bBSGCoolingLineValveCLose_c";
    internal string TankRecipeValue => ".lrBSGTankRecipeValue_cs";
    internal string RecipeValueRange => ".lrBSGRecipeValueRange";
    internal string MinimumThreshold => ".lrBSGMinimumThreshold";
    internal string MaximumThreshold => ".lrBSGMaximumThreshold";
    internal string InflateLeadValue => ".lrBSGInflateLeadValue";
    internal string ExhaustLeadValue => ".lrBSGExhaustLeadValue";
    internal string ErrorMessage => ".strBsgErrMsg";
}

internal sealed record TransferRouteProfile(
    string FsmState,
    string Start,
    string Stop,
    bool RequiresWaferSlot,
    bool IsLeftSide,
    bool RequiresPreHeat)
{
    internal static TransferRouteProfile Create(
        string routeName,
        bool requiresWaferSlot,
        bool isLeftSide,
        bool requiresPreHeat) => new(
            FsmState: $".st{routeName}_FsmState_s",
            Start: $".bStart_{routeName}_c",
            Stop: $".bStop_{routeName}_c",
            RequiresWaferSlot: requiresWaferSlot,
            IsLeftSide: isLeftSide,
            RequiresPreHeat: requiresPreHeat);
}
