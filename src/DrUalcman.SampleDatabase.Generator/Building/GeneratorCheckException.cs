namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>The build stopped: a statement failed, or the database is not what its edition promises.</summary>
public sealed class GeneratorCheckException(string message) : Exception(message);
