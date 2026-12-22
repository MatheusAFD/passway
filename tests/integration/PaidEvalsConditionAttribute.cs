namespace Passway.Integration.Tests;

[AttributeUsage(AttributeTargets.Class)]
public sealed class PaidEvalsConditionAttribute : ConditionBaseAttribute
{
    private const string Variable = "PASSWAY_RUN_PAID_EVALS";

    public PaidEvalsConditionAttribute()
        : base(ConditionMode.Include) => IgnoreMessage = $"Calls the paid model. Set {Variable}=1 to run it.";

    public override string GroupName => nameof(PaidEvalsConditionAttribute);

    public override bool IsConditionMet => Environment.GetEnvironmentVariable(Variable) == "1";
}
