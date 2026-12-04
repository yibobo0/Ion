using System.Text;
using Ion.Hardware.Plc.Models;

namespace Ion.Hardware.Plc.Beckhoff;

internal sealed class BeckhoffPlcAxis(BeckhoffPlcController controller, PlcAxisId axisId, AxisSymbolProfile profile)
    : IPlcAxis
{
    public PlcAxisId AxisId => axisId;

    public bool SupportsVelocitySetting => profile.VelocityArrayIndex.HasValue;

    public Task EnableAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Power, true, cancellationToken);

    public Task DisableAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Power, false, cancellationToken);

    public Task HomeAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Home, true, cancellationToken);

    public Task MoveAbsoluteAsync(double position, CancellationToken cancellationToken = default)
        => controller.ExecuteExclusiveIoAsync(async ct =>
        {
            await controller.WriteDoubleCachedCoreAsync(profile.AbsPos, position, ct).ConfigureAwait(false);
            await controller.WriteBoolCachedCoreAsync(profile.MoveAbs, true, ct).ConfigureAwait(false);
        }, $"轴 {axisId} 绝对定位", cancellationToken);

    public Task MoveRelativeAsync(double distance, CancellationToken cancellationToken = default)
        => controller.ExecuteExclusiveIoAsync(async ct =>
        {
            await controller.WriteDoubleCachedCoreAsync(profile.RelatvDistance, distance, ct).ConfigureAwait(false);
            await controller.WriteBoolCachedCoreAsync(profile.MoveRelatv, true, ct).ConfigureAwait(false);
        }, $"轴 {axisId} 相对定位", cancellationToken);

    public Task SetVelocityAsync(double velocity, CancellationToken cancellationToken = default)
    {
        string elementSymbol = profile.GetVelocityElementSymbol();
        return controller.ExecuteExclusiveIoAsync(
            ct => controller.WriteDoubleTransientCoreAsync(elementSymbol, velocity, ct),
            $"设置轴 {axisId} 速度",
            cancellationToken);
    }

    public Task SetOverrideAsync(double overridePercent, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.Override, overridePercent, cancellationToken);

    public Task StartJogForwardAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.JogForward, true, cancellationToken);

    public Task StopJogForwardAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.JogForward, false, cancellationToken);

    public Task StartJogBackwardAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.JogBackward, true, cancellationToken);

    public Task StopJogBackwardAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.JogBackward, false, cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Stop, true, cancellationToken);

    public Task ResetAlarmAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Reset, true, cancellationToken);

    public Task StartInitAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.StartInit, true, cancellationToken);

    public Task StopInitAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.StopInit, true, cancellationToken);
}

internal sealed class BeckhoffPlcRobot(BeckhoffPlcController controller, RobotSide side, RobotSymbolProfile profile)
    : IPlcRobot
{
    public RobotSide Side => side;

    public Task StartInitAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.StartInit, true, cancellationToken);

    public Task StopInitAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.StopInit, true, cancellationToken);

    public Task EnableAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Enable, true, cancellationToken);

    public Task DisableAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Enable, false, cancellationToken);

    public Task SearchOriginAsync(RobotAxis axis, CancellationToken cancellationToken = default)
    {
        string symbol = axis switch
        {
            RobotAxis.Arm => profile.SearchArmOrigin,
            RobotAxis.Theta => profile.SearchThetaOrigin,
            RobotAxis.Z => profile.SearchAxisZOrigin,
            _ => throw new ArgumentOutOfRangeException(nameof(axis)),
        };
        return controller.WriteBoolCommandAsync(symbol, true, cancellationToken);
    }

    public Task ReturnOriginAsync(RobotAxis axis, CancellationToken cancellationToken = default)
    {
        string symbol = axis switch
        {
            RobotAxis.Arm => profile.ReturnArmOrigin,
            RobotAxis.Theta => profile.ReturnThetaOrigin,
            RobotAxis.Z => profile.ReturnAxisZOrigin,
            _ => throw new ArgumentOutOfRangeException(nameof(axis)),
        };
        return controller.WriteBoolCommandAsync(symbol, true, cancellationToken);
    }

    public Task MoveAbsoluteAsync(RobotAxis axis, double position, CancellationToken cancellationToken = default)
    {
        (string posSymbol, short axisMask) = axis switch
        {
            RobotAxis.Arm => (profile.AbsMoveArmPos, (short)1),
            RobotAxis.Theta => (profile.AbsMoveThetaPos, (short)2),
            RobotAxis.Z => (profile.AbsMoveAxisZPos, (short)4),
            _ => throw new ArgumentOutOfRangeException(nameof(axis)),
        };

        return controller.ExecuteExclusiveIoAsync(async ct =>
        {
            await controller.WriteDoubleCachedCoreAsync(posSymbol, position, ct).ConfigureAwait(false);
            await controller.WriteInt16CachedCoreAsync(profile.AbsMoveAxis, axisMask, ct).ConfigureAwait(false);
            await controller.WriteBoolCachedCoreAsync(profile.AbsMoveTrigger, true, ct).ConfigureAwait(false);
        }, $"{side} 机械手 {axis} 轴绝对定位", cancellationToken);
    }

    public Task JogAsync(RobotAxis axis, RobotJogDirection direction, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(direction))
            throw new ArgumentOutOfRangeException(nameof(direction));

        string symbol = (axis, direction) switch
        {
            (RobotAxis.Arm, RobotJogDirection.Forward) => profile.ArmJogCW,
            (RobotAxis.Arm, RobotJogDirection.Backward) => profile.ArmJogCCW,
            (RobotAxis.Theta, RobotJogDirection.Forward) => profile.ThetaJogCW,
            (RobotAxis.Theta, RobotJogDirection.Backward) => profile.ThetaJogCCW,
            (RobotAxis.Z, RobotJogDirection.Forward) => profile.AxisZJogCW,
            (RobotAxis.Z, RobotJogDirection.Backward) => profile.AxisZJogCCW,
            _ => throw new ArgumentOutOfRangeException(nameof(axis)),
        };

        return controller.WriteBoolCommandAsync(symbol, true, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.StopOperation, true, cancellationToken);

    public Task ClearErrorAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.ClearError, true, cancellationToken);

    public Task SendRawCommandAsync(string command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command))
            throw new ArgumentException("机械手原始指令不能为空。", nameof(command));
        if (Encoding.Latin1.GetByteCount(command) > BeckhoffSnapshotDecoder.PlcStringSize - 1)
            throw new ArgumentOutOfRangeException(nameof(command), "机械手原始指令长度不能超过 80 字节。");

        return controller.ExecuteExclusiveIoAsync(async ct =>
        {
            await controller.WritePlcAnsiStringCachedCoreAsync(profile.SendCmdString, command, ct).ConfigureAwait(false);
            await controller.WriteBoolCachedCoreAsync(profile.SendCmdTrigger, true, ct).ConfigureAwait(false);
        }, $"发送 {side} 机械手原始指令", cancellationToken);
    }

    public Task MoveToPointAsync(ushort pointNumber, CancellationToken cancellationToken = default)
    {
        ValidatePointNumber(pointNumber);
        return controller.WriteUInt16CommandAsync(profile.PointMove, pointNumber, cancellationToken);
    }

    public Task SetPointAsync(
        ushort pointNumber,
        double armPosition,
        double thetaPosition,
        double zPosition,
        CancellationToken cancellationToken = default)
    {
        ValidatePointNumber(pointNumber);
        return controller.ExecuteExclusiveIoAsync(async ct =>
        {
            await controller.WriteUInt16CachedCoreAsync(profile.PointSet, pointNumber, ct).ConfigureAwait(false);
            await controller.WriteDoubleTransientCoreAsync(profile.GetPointElementSymbol(1, pointNumber), armPosition, ct).ConfigureAwait(false);
            await controller.WriteDoubleTransientCoreAsync(profile.GetPointElementSymbol(2, pointNumber), thetaPosition, ct).ConfigureAwait(false);
            await controller.WriteDoubleTransientCoreAsync(profile.GetPointElementSymbol(3, pointNumber), zPosition, ct).ConfigureAwait(false);
        }, $"设置 {side} 机械手点位 {pointNumber}", cancellationToken);
    }

    public Task SavePointsAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.SavePoints, true, cancellationToken);

    public Task SaveParametersAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.SaveParameters, true, cancellationToken);

    public Task SetAxisMotionParameterAsync(
        RobotAxis axis,
        RobotMotionParameter parameter,
        ushort value,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(parameter))
            throw new ArgumentOutOfRangeException(nameof(parameter));

        string symbol = (axis, parameter) switch
        {
            (RobotAxis.Arm, RobotMotionParameter.AutoSpeed) => profile.ArmHighSpeed,
            (RobotAxis.Arm, RobotMotionParameter.ManualSpeed) => profile.ArmLowSpeed,
            (RobotAxis.Arm, RobotMotionParameter.Acceleration) => profile.ArmAcceleration,
            (RobotAxis.Theta, RobotMotionParameter.AutoSpeed) => profile.ThetaHighSpeed,
            (RobotAxis.Theta, RobotMotionParameter.ManualSpeed) => profile.ThetaLowSpeed,
            (RobotAxis.Theta, RobotMotionParameter.Acceleration) => profile.ThetaAcceleration,
            (RobotAxis.Z, RobotMotionParameter.AutoSpeed) => profile.ZHighSpeed,
            (RobotAxis.Z, RobotMotionParameter.ManualSpeed) => profile.ZLowSpeed,
            (RobotAxis.Z, RobotMotionParameter.Acceleration) => profile.ZAcceleration,
            _ => throw new ArgumentOutOfRangeException(nameof(axis)),
        };

        return controller.WriteUInt16CommandAsync(symbol, value, cancellationToken);
    }

    public Task SetPickUpZDistanceAsync(int stationNumber, double distance, CancellationToken cancellationToken = default)
    {
        if (stationNumber is < 1 or > 5)
            throw new ArgumentOutOfRangeException(nameof(stationNumber), "机械手工位编号必须在 1 到 5 之间。");

        string symbol = profile.GetUpDistanceElementSymbol(stationNumber);
        return controller.ExecuteExclusiveIoAsync(
            ct => controller.WriteDoubleTransientCoreAsync(symbol, distance, ct),
            $"设置 {side} 机械手工位 {stationNumber} 抬升距离",
            cancellationToken);
    }

    public Task RequestParametersAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.QueryParameters, true, cancellationToken);

    public Task<RobotParametersData> ReadParametersAsync(CancellationToken cancellationToken = default)
        => controller.ExecuteExclusiveIoAsync(async ct =>
        {
            byte[] paraBuffer = new byte[BeckhoffSnapshotDecoder.RobotParametersSize];
            byte[] distBuffer = new byte[BeckhoffSnapshotDecoder.RobotUpDistanceSize];

            int paraRead = await controller.ReadCachedCoreAsync(profile.Parameters, paraBuffer, ct).ConfigureAwait(false);
            int distRead = await controller.ReadCachedCoreAsync(profile.UpDistanceArray, distBuffer, ct).ConfigureAwait(false);

            return BeckhoffPlcController.DecodeOrWrap(
                () => BeckhoffSnapshotDecoder.DecodeRobotParameters(
                    paraBuffer.AsSpan(0, paraRead),
                    distBuffer.AsSpan(0, distRead)),
                profile.Parameters);
        }, $"读取 {side} 机械手参数块", cancellationToken);

    private static void ValidatePointNumber(ushort pointNumber)
    {
        if (pointNumber is < 1 or > 30)
            throw new ArgumentOutOfRangeException(nameof(pointNumber), "机械手点位编号必须在 1 到 30 之间。");
    }
}

internal sealed class BeckhoffPlcEchuck(BeckhoffPlcController controller, EchuckId chuckId, EchuckSymbolProfile profile)
    : IPlcEchuck
{
    public EchuckId ChuckId => chuckId;

    public Task CatchAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Catch, true, cancellationToken);

    public Task ReleaseAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Release, true, cancellationToken);

    public Task ResetAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Reset, true, cancellationToken);

    public Task ZeroCapacitanceAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.ZeroC, true, cancellationToken);

    public Task ResetZeroAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.ResetZero, true, cancellationToken);

    public Task SetOffsetEnabledAsync(bool enabled, CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(enabled ? profile.OffsetEnable : profile.OffsetDisable, true, cancellationToken);

    public Task SetOffsetSourceAsync(EchuckSource source, CancellationToken cancellationToken = default)
    {
        string symbol = source switch
        {
            EchuckSource.Internal => profile.OffsetSourceInternal,
            EchuckSource.External => profile.OffsetSourceExternal,
            _ => throw new ArgumentOutOfRangeException(nameof(source)),
        };
        return controller.WriteBoolCommandAsync(symbol, true, cancellationToken);
    }

    public Task SetOffsetPolarityAsync(EchuckPolarity polarity, CancellationToken cancellationToken = default)
    {
        string symbol = polarity switch
        {
            EchuckPolarity.Positive => profile.OffsetPolarityPositive,
            EchuckPolarity.Negative => profile.OffsetPolarityNegative,
            _ => throw new ArgumentOutOfRangeException(nameof(polarity)),
        };
        return controller.WriteBoolCommandAsync(symbol, true, cancellationToken);
    }

    public Task SetAmplitudeSourceAsync(EchuckSource source, CancellationToken cancellationToken = default)
    {
        string symbol = source switch
        {
            EchuckSource.Internal => profile.AmplitudeSourceInternal,
            EchuckSource.External => profile.AmplitudeSourceExternal,
            _ => throw new ArgumentOutOfRangeException(nameof(source)),
        };
        return controller.WriteBoolCommandAsync(symbol, true, cancellationToken);
    }

    public Task SetPolaritySwitchEnabledAsync(bool enabled, CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(enabled ? profile.PolaritySwitchEnable : profile.PolaritySwitchDisable, true, cancellationToken);

    public Task SetOperatingModeAsync(EchuckOperatingMode mode, CancellationToken cancellationToken = default)
    {
        string symbol = mode switch
        {
            EchuckOperatingMode.Coulomb => profile.OperatingModeCoul,
            EchuckOperatingMode.JohnsenRahbek => profile.OperatingModeJR,
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };
        return controller.WriteBoolCommandAsync(symbol, true, cancellationToken);
    }

    public Task SetCapacitanceRangeAsync(short mode, CancellationToken cancellationToken = default)
        => controller.WriteInt16CommandAsync(profile.CRange, mode, cancellationToken);

    public Task SetOffsetValueAsync(short value, CancellationToken cancellationToken = default)
        => controller.WriteInt16CommandAsync(profile.OffsetValue, value, cancellationToken);

    public Task SetAmplitudeValueAsync(short value, CancellationToken cancellationToken = default)
        => controller.WriteInt16CommandAsync(profile.AmplitudeValue, value, cancellationToken);

    public Task SetOverCurrentThresholdAsync(double value, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.OverCurrentThreshold, value, cancellationToken);

    public Task SetWaferPresentThresholdAsync(double value, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.WaferPresentThreshold, value, cancellationToken);

    public Task SetWaferClampedThresholdAsync(double value, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.WaferClampedThreshold, value, cancellationToken);

    public Task SetCatchedDelayTimeAsync(double value, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.CatchedDelayTime, value, cancellationToken);

    public Task SetReleasedDelayTimeAsync(double value, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.ReleasedDelayTime, value, cancellationToken);

    public Task SetCatchedVoltageThresholdAsync(short value, CancellationToken cancellationToken = default)
        => controller.WriteInt16CommandAsync(profile.CatchedVoltageThreshold, value, cancellationToken);

    public Task SetReleasedVoltageThresholdAsync(short value, CancellationToken cancellationToken = default)
        => controller.WriteInt16CommandAsync(profile.ReleasedVoltageThreshold, value, cancellationToken);
}

internal sealed class BeckhoffPlcBsg(BeckhoffPlcController controller, BsgSymbolProfile profile) : IPlcBsg
{
    public Task PrepareAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Prepare, true, cancellationToken);

    public Task OpenAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Open, true, cancellationToken);

    public Task CloseAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Close, true, cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Stop, true, cancellationToken);

    public Task ResetAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.Reset, true, cancellationToken);

    public Task StartPumpAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.PumpRun, true, cancellationToken);

    public Task StopPumpAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(profile.PumpStop, true, cancellationToken);

    public Task SetPumpValveAsync(bool open, CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(open ? profile.PumpValveOpen : profile.PumpValveClose, true, cancellationToken);

    public Task SetVentValveAsync(bool open, CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(open ? profile.VentValveOpen : profile.VentValveClose, true, cancellationToken);

    public Task SetCoolingValveAsync(bool open, CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(open ? profile.CoolingValveOpen : profile.CoolingValveClose, true, cancellationToken);

    public Task SetCoolingLineValveAsync(bool open, CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(open ? profile.CoolingLineValveOpen : profile.CoolingLineValveClose, true, cancellationToken);

    public Task SetTankRecipeValueAsync(double value, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.TankRecipeValue, value, cancellationToken);

    public Task SetRecipeValueRangeAsync(double value, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.RecipeValueRange, value, cancellationToken);

    public Task SetMinimumThresholdAsync(double value, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.MinimumThreshold, value, cancellationToken);

    public Task SetMaximumThresholdAsync(double value, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.MaximumThreshold, value, cancellationToken);

    public Task SetInflateLeadValueAsync(double value, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.InflateLeadValue, value, cancellationToken);

    public Task SetExhaustLeadValueAsync(double value, CancellationToken cancellationToken = default)
        => controller.WriteDoubleCommandAsync(profile.ExhaustLeadValue, value, cancellationToken);

    public Task<BsgConfigData> ReadConfigAsync(CancellationToken cancellationToken = default)
        => controller.ExecuteExclusiveIoAsync(async ct =>
        {
            double range = await controller.ReadDoubleCachedCoreAsync(profile.RecipeValueRange, ct).ConfigureAwait(false);
            double minThreshold = await controller.ReadDoubleCachedCoreAsync(profile.MinimumThreshold, ct).ConfigureAwait(false);
            double maxThreshold = await controller.ReadDoubleCachedCoreAsync(profile.MaximumThreshold, ct).ConfigureAwait(false);
            double inflateLead = await controller.ReadDoubleCachedCoreAsync(profile.InflateLeadValue, ct).ConfigureAwait(false);
            double exhaustLead = await controller.ReadDoubleCachedCoreAsync(profile.ExhaustLeadValue, ct).ConfigureAwait(false);
            string errMsg = await controller.ReadPlcAnsiStringCachedCoreAsync(profile.ErrorMessage, ct).ConfigureAwait(false);

            return new BsgConfigData
            {
                RecipeValueRange = range,
                MinimumThreshold = minThreshold,
                MaximumThreshold = maxThreshold,
                InflateLeadValue = inflateLead,
                ExhaustLeadValue = exhaustLead,
                ErrorMessage = errMsg,
            };
        }, "读取 BSG 配置参数", cancellationToken);
}

internal sealed class BeckhoffPlcTransfer(BeckhoffPlcController controller) : IPlcTransfer
{
    public Task StartRouteAsync(
        TransferRoute route,
        TransferRouteOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (!BeckhoffSymbolMap.TransferRoutes.TryGetValue(route, out TransferRouteProfile? profile))
            throw new ArgumentOutOfRangeException(nameof(route));

        TransferRouteOptions effective = options ?? new TransferRouteOptions();
        return controller.ExecuteExclusiveIoAsync(async ct =>
        {
            if (profile.RequiresWaferSlot)
            {
                string waferNumSymbol = profile.IsLeftSide ? BeckhoffSymbolMap.LeftWaferNumber : BeckhoffSymbolMap.RightWaferNumber;
                string cassetteTypeSymbol = profile.IsLeftSide ? BeckhoffSymbolMap.LeftCassetteType : BeckhoffSymbolMap.RightCassetteType;
                await controller.WriteInt16CachedCoreAsync(waferNumSymbol, effective.WaferSlot, ct).ConfigureAwait(false);
                await controller.WriteInt16CachedCoreAsync(cassetteTypeSymbol, effective.CassetteType, ct).ConfigureAwait(false);
            }

            if (profile.RequiresPreHeat)
            {
                await controller.WriteBoolCachedCoreAsync(BeckhoffSymbolMap.NeedPreHeat, effective.PreHeat, ct).ConfigureAwait(false);
            }

            await controller.WriteBoolCachedCoreAsync(profile.Start, true, ct).ConfigureAwait(false);
        }, $"启动传片路径 {route}", cancellationToken);
    }

    public Task StopRouteAsync(TransferRoute route, CancellationToken cancellationToken = default)
    {
        if (!BeckhoffSymbolMap.TransferRoutes.TryGetValue(route, out TransferRouteProfile? profile))
            throw new ArgumentOutOfRangeException(nameof(route));

        return controller.WriteBoolCommandAsync(profile.Stop, true, cancellationToken);
    }

    public Task StartAutoTransferAsync(AutoTransferMode mode, CancellationToken cancellationToken = default)
    {
        (bool useLeftElevator, string triggerSymbol) = mode switch
        {
            AutoTransferMode.LeftDualRobot => (true, BeckhoffSymbolMap.StartLeftTransfer),
            AutoTransferMode.RightDualRobot => (false, BeckhoffSymbolMap.StartRightTransfer),
            AutoTransferMode.LeftSingleRobot => (true, BeckhoffSymbolMap.StartSingleLeftTransfer),
            AutoTransferMode.RightSingleRobot => (false, BeckhoffSymbolMap.StartSingleRightTransfer),
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };

        return controller.ExecuteExclusiveIoAsync(async ct =>
        {
            await controller.WriteBoolCachedCoreAsync(BeckhoffSymbolMap.IfUseLeftElevator, useLeftElevator, ct).ConfigureAwait(false);
            await controller.WriteBoolCachedCoreAsync(triggerSymbol, true, ct).ConfigureAwait(false);
        }, $"启动自动传片 {mode}", cancellationToken);
    }

    public Task StopAutoTransferAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(BeckhoffSymbolMap.StopTransfer, true, cancellationToken);

    public Task StartMapAsync(RobotSide side, short cassetteType = 1, CancellationToken cancellationToken = default)
    {
        (string cassetteSymbol, string startSymbol) = side switch
        {
            RobotSide.Left => (BeckhoffSymbolMap.LeftCassetteType, BeckhoffSymbolMap.StartLeftMap),
            RobotSide.Right => (BeckhoffSymbolMap.RightCassetteType, BeckhoffSymbolMap.StartRightMap),
            _ => throw new ArgumentOutOfRangeException(nameof(side)),
        };

        return controller.ExecuteExclusiveIoAsync(async ct =>
        {
            await controller.WriteInt16CachedCoreAsync(cassetteSymbol, cassetteType, ct).ConfigureAwait(false);
            await controller.WriteBoolCachedCoreAsync(startSymbol, true, ct).ConfigureAwait(false);
        }, $"启动 {side} 侧 Mapping", cancellationToken);
    }

    public Task StopMapAsync(RobotSide side, CancellationToken cancellationToken = default)
    {
        string stopSymbol = side switch
        {
            RobotSide.Left => BeckhoffSymbolMap.StopLeftMap,
            RobotSide.Right => BeckhoffSymbolMap.StopRightMap,
            _ => throw new ArgumentOutOfRangeException(nameof(side)),
        };
        return controller.WriteBoolCommandAsync(stopSymbol, true, cancellationToken);
    }

    public Task StartWaferTwistAsync(bool fromLeft, double angle, CancellationToken cancellationToken = default)
        => controller.ExecuteExclusiveIoAsync(async ct =>
        {
            await controller.WriteBoolCachedCoreAsync(BeckhoffSymbolMap.WaferTwistFromLeft, fromLeft, ct).ConfigureAwait(false);
            await controller.WriteDoubleCachedCoreAsync(BeckhoffSymbolMap.TwistAngle, angle, ct).ConfigureAwait(false);
            await controller.WriteBoolCachedCoreAsync(BeckhoffSymbolMap.StartWaferTwist, true, ct).ConfigureAwait(false);
        }, "启动晶圆定向", cancellationToken);

    public Task StopWaferTwistAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(BeckhoffSymbolMap.StopWaferTwist, true, cancellationToken);

    public Task ClearPlcErrorAsync(CancellationToken cancellationToken = default)
        => controller.WriteBoolCommandAsync(BeckhoffSymbolMap.ResetError, true, cancellationToken);
}
