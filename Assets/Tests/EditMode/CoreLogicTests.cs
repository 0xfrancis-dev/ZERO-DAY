using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ZeroDay.Tests
{
    public class ScoreCalculatorTests
    {
        static ScoreInput Perfect()
        {
            return new ScoreInput
            {
                keyTotal = 3, keyReviewed = 3, evidenceTotal = 5, correctFlags = 5,
                investigationStarted = true, analysisCompleted = true,
                evaluation = DecisionEvaluation.Correct, elapsedSeconds = 100f, targetSeconds = 240f
            };
        }

        [Test]
        public void PerfectRun_Scores100_ExcellentAndPassed()
        {
            MissionScore s = ScoreCalculator.Calculate(Perfect());
            Assert.AreEqual(100, s.total);
            Assert.AreEqual(PerformanceRating.Excellent, s.rating);
            Assert.IsTrue(s.passed);
        }

        [Test]
        public void DangerousAllow_FailsAndIsPenalised()
        {
            ScoreInput i = Perfect();
            i.evaluation = DecisionEvaluation.Incorrect;
            i.dangerousAllow = true;
            MissionScore s = ScoreCalculator.Calculate(i);
            Assert.IsFalse(s.passed);
            Assert.AreEqual(ScoreCalculator.DangerousAllowPenalty, s.penalty);
            Assert.Less(s.total, 60);
        }

        [Test]
        public void CorrectDecisionWithMinimalInvestigation_DoesNotPass()
        {
            ScoreInput i = Perfect();
            i.keyReviewed = 1;
            i.correctFlags = 0;
            MissionScore s = ScoreCalculator.Calculate(i);
            Assert.Less(s.total, ScoreCalculator.PassMark);
            Assert.IsFalse(s.passed);
        }

        [Test]
        public void PartialDecision_EarnsHalfDecisionPoints()
        {
            ScoreInput i = Perfect();
            i.evaluation = DecisionEvaluation.Partial;
            Assert.AreEqual(ScoreCalculator.DecisionMax / 2, ScoreCalculator.Calculate(i).decisionPoints);
        }

        [Test]
        public void VerySlowRun_LosesAllTimePoints()
        {
            ScoreInput i = Perfect();
            i.elapsedSeconds = i.targetSeconds * 3f;
            Assert.AreEqual(0, ScoreCalculator.Calculate(i).timePoints);
        }
    }

    public class DecisionAndAnalysisTests
    {
        static EvidenceData Evidence(string id, bool indicator, Severity risk)
        {
            var e = ScriptableObject.CreateInstance<EvidenceData>();
            e.evidenceId = id;
            e.displayName = id;
            e.isIndicator = indicator;
            e.riskSignificance = risk;
            e.investigationRelevance = "relevance of " + id;
            return e;
        }

        static MissionData Mission()
        {
            var m = ScriptableObject.CreateInstance<MissionData>();
            m.missionId = 99;
            m.incidentSummary = "Test incident.";
            m.expectedDecision = SecurityDecision.BlockAccess;
            m.partialDecision = SecurityDecision.IsolateDevice;
            m.evidence = new List<EvidenceData>
            {
                Evidence("a", true, Severity.High), Evidence("b", true, Severity.Medium),
                Evidence("c", true, Severity.High), Evidence("d", false, Severity.Low), Evidence("e", false, Severity.Low)
            };
            return m;
        }

        [Test]
        public void Evaluator_GradesCorrectPartialIncorrect()
        {
            MissionData m = Mission();
            Assert.AreEqual(DecisionEvaluation.Correct, DecisionEvaluator.Evaluate(m, SecurityDecision.BlockAccess));
            Assert.AreEqual(DecisionEvaluation.Partial, DecisionEvaluator.Evaluate(m, SecurityDecision.IsolateDevice));
            Assert.AreEqual(DecisionEvaluation.Incorrect, DecisionEvaluator.Evaluate(m, SecurityDecision.AllowAccess));
            Assert.AreEqual(DecisionEvaluation.None, DecisionEvaluator.Evaluate(m, SecurityDecision.None));
            Assert.IsTrue(DecisionEvaluator.IsDangerousAllow(m, SecurityDecision.AllowAccess));
            Assert.IsFalse(DecisionEvaluator.IsDangerousAllow(m, SecurityDecision.BlockAccess));
        }

        [Test]
        public void Analyzer_OneIndicator_IsInconclusiveAndRecommendsNothing()
        {
            MissionData m = Mission();
            ThreatAnalysisResult r = ThreatAnalyzer.Analyze(m, new[] { m.evidence[0] }, null);
            Assert.IsFalse(r.isConclusive);
            Assert.AreEqual(SecurityDecision.None, r.recommendedDecision);
            StringAssert.StartsWith("INCONCLUSIVE", r.summary);
        }

        [Test]
        public void Analyzer_TwoOfThreeIndicators_IsConclusive()
        {
            MissionData m = Mission();
            ThreatAnalysisResult r = ThreatAnalyzer.Analyze(m, new[] { m.evidence[0], m.evidence[1] }, null);
            Assert.IsTrue(r.isConclusive);
            Assert.AreEqual(SecurityDecision.BlockAccess, r.recommendedDecision);
            Assert.AreEqual(2, r.indicatorsFound);
        }

        [Test]
        public void Analyzer_FullEvidence_EscalatesSeverity()
        {
            MissionData m = Mission();
            ThreatAnalysisResult r = ThreatAnalyzer.Analyze(m, new[] { m.evidence[0], m.evidence[1], m.evidence[2] }, null);
            Assert.AreEqual(Severity.Critical, r.assessedSeverity);
        }

        [Test]
        public void Analyzer_FlaggingBenignItemSuspicious_IsReportedAsFalsePositive()
        {
            MissionData m = Mission();
            EvidenceData benign = m.evidence[3];
            ThreatAnalysisResult r = ThreatAnalyzer.Analyze(m, new[] { m.evidence[0], benign },
                e => e == benign ? EvidenceFlag.Suspicious : EvidenceFlag.Unflagged);
            Assert.AreEqual(1, r.falsePositives.Count);
        }

        [Test]
        public void Analyzer_NoIndicators_HasLowSeverity()
        {
            MissionData m = Mission();
            ThreatAnalysisResult r = ThreatAnalyzer.Analyze(m, new[] { m.evidence[3] }, null);
            Assert.AreEqual(Severity.Low, r.assessedSeverity);
            Assert.AreEqual(0, r.indicatorsFound);
        }
    }

    public class PersistenceTests
    {
        [Test]
        public void JsonFile_RoundTripsProgressAndKeepsBackup()
        {
            string dir = Path.Combine(Path.GetTempPath(), "zeroday_test_" + System.Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "progress.json");
            try
            {
                var data = new ProgressData { hasStarted = true, lastPlayedMissionId = 3 };
                data.unlockedMissionIds.Add(2);
                data.records.Add(new MissionRecord { missionId = 1, completed = true, bestScore = 88, attempts = 2 });

                Assert.IsTrue(JsonFile.Write(path, data));
                data.lastPlayedMissionId = 4;
                Assert.IsTrue(JsonFile.Write(path, data));
                Assert.IsTrue(File.Exists(path + ".bak"));

                ProgressData loaded;
                Assert.IsTrue(JsonFile.TryRead(path, out loaded));
                Assert.AreEqual(4, loaded.lastPlayedMissionId);
                Assert.AreEqual(88, loaded.records[0].bestScore);
                Assert.Contains(2, loaded.unlockedMissionIds);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Test]
        public void JsonFile_FallsBackToBackupWhenMainFileIsCorrupt()
        {
            string dir = Path.Combine(Path.GetTempPath(), "zeroday_test_" + System.Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "progress.json");
            try
            {
                var data = new ProgressData { lastPlayedMissionId = 2 };
                JsonFile.Write(path, data);
                data.lastPlayedMissionId = 5;
                JsonFile.Write(path, data);              // creates .bak holding the id-2 save
                File.WriteAllText(path, "{ this is not json");
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Could not read"));

                ProgressData loaded;
                Assert.IsTrue(JsonFile.TryRead(path, out loaded));
                Assert.AreEqual(2, loaded.lastPlayedMissionId);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }
    }

    public class MissionDataTests
    {
        [Test]
        public void GeneratedMissionDatabase_PassesValidation()
        {
            var db = Resources.Load<MissionDatabase>("MissionDatabase");
            if (db == null) Assert.Ignore("Run 'ZERO-DAY > Generate Mission Data' first.");

            Assert.AreEqual(5, db.Count);
            Assert.IsEmpty(db.Validate());
        }
    }
}
