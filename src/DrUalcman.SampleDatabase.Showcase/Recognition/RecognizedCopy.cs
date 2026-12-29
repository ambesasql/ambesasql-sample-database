using DrUalcman.SampleDatabase.Showcase.Copies;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public sealed record RecognizedCopy(CopyRecognitionState State, SampleCopyEdition? Edition, string HowItWasRecognized)
{
    public const string NOT_A_SAMPLE_COPY_TEXT = "This is not a copy of the sample database";
    public const string NO_COPY_RESTORED_TEXT = "No copy of the sample database is restored yet";

    public bool IsSampleCopy => State == CopyRecognitionState.SampleCopy;

    public string Headline
    {
        get
        {
            string headline = State switch
            {
                CopyRecognitionState.SampleCopy => $"The copy of AmbesaSQL® {Edition}",
                CopyRecognitionState.NotASampleCopy => NOT_A_SAMPLE_COPY_TEXT,
                _ => NO_COPY_RESTORED_TEXT
            };
            return headline;
        }
    }
}
