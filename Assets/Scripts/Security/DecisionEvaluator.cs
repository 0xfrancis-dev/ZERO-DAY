namespace ZeroDay
{
    /// <summary>Pure decision-grading logic (no Unity runtime state; unit-testable).</summary>
    public static class DecisionEvaluator
    {
        public static DecisionEvaluation Evaluate(MissionData mission, SecurityDecision decision)
        {
            if (mission == null || decision == SecurityDecision.None) return DecisionEvaluation.None;
            if (decision == mission.expectedDecision) return DecisionEvaluation.Correct;
            if (mission.partialDecision != SecurityDecision.None && decision == mission.partialDecision)
                return DecisionEvaluation.Partial;
            return DecisionEvaluation.Incorrect;
        }

        /// <summary>Allowing access to a real threat is the worst possible outcome and is penalised extra.</summary>
        public static bool IsDangerousAllow(MissionData mission, SecurityDecision decision)
        {
            return mission != null && decision == SecurityDecision.AllowAccess
                && mission.expectedDecision != SecurityDecision.AllowAccess;
        }
    }
}
