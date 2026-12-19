namespace PlantPulse.Domain.Enums;

public enum DeviceType
{
    Sensor = 0,
    Plc = 1,
    Gateway = 2,
    Meter = 3
}

/// <summary>The numeric channels a reading can carry. Rules are written against one of these.</summary>
public enum Metric
{
    Temperature = 0,
    Pressure = 1
}

public enum ComparisonOperator
{
    GreaterThan = 0,
    LessThan = 1
}

public enum AlertSeverity
{
    Warning = 0,
    Critical = 1
}

public enum AlertStatus
{
    Open = 0,
    Acknowledged = 1,
    Resolved = 2
}

public enum AlertEventType
{
    Opened = 0,
    Acknowledged = 1,
    Resolved = 2
}
