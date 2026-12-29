using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Activity;

public sealed record SimulatorActionResult(SimulatorAction Action, bool Succeeded, string WhatItDid, IReadOnlyList<StatementOutcome> Outcomes,
    SimulatedOrderLine? PlacedLine = null, long? OrderNumber = null);
