namespace RecycleItem;

public enum QuestStep { NotStarted, ArchitectMet, ForgeMet, AssistantMet, GrindleMet, LootTaken, Done }

/// <summary>Pure quest order, kept free of game types so it can be tested.</summary>
public static class QuestProgress
{
    public static QuestStep Parse(int saved) =>
        saved < 0 ? QuestStep.NotStarted : saved > (int)QuestStep.Done ? QuestStep.Done : (QuestStep)saved;

    /// <summary>Step after finishing <paramref name="from"/>; unchanged if the quest is not there (never skips, never goes back).</summary>
    public static QuestStep Advance(QuestStep current, QuestStep from) =>
        current == from && from != QuestStep.Done ? from + 1 : current;
}
