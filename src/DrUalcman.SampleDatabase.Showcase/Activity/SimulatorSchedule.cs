namespace DrUalcman.SampleDatabase.Showcase.Activity;

public static class SimulatorSchedule
{
    public const int STEPS_PER_ROUND = 10;
    public const int FLAGGED_REVIEW_STEP = 4;
    public const int SALE_BELOW_THE_MINIMUM_STEP = 9;

    public static SimulatorAction ActionAt(int step)
    {
        int stepInTheRound = step % STEPS_PER_ROUND;
        SimulatorAction action = stepInTheRound switch
        {
            FLAGGED_REVIEW_STEP => SimulatorAction.FlaggedReview,
            SALE_BELOW_THE_MINIMUM_STEP => SimulatorAction.SaleBelowTheMinimum,
            _ => SimulatorAction.Order
        };
        return action;
    }
}
