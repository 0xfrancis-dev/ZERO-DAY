import React, { useState } from 'react';
import { Pressable, Text, View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { ApiError, friendlyMessage } from '../../src/api/errors';
import type { AnswerMap, AnswerValue, AssessmentQuestion, SubmitAssessmentResponse } from '../../src/api/types';
import { useAuth } from '../../src/auth/AuthContext';
import { Badge, Body, Button, Card, ErrorView, Field, H1, H2, LoadingView, Notice, Screen } from '../../src/components/ui';
import { useResource } from '../../src/hooks/useResource';
import { attemptsLabel, buildAnswerPayload, toggleMulti, unansweredQuestions } from '../../src/logic/assessment';
import { colors, radius, space, TOUCH } from '../../src/theme';

function Option({ label, selected, onPress, kind }: { label: string; selected: boolean; onPress: () => void; kind: 'radio' | 'check' }) {
  return (
    <Pressable
      accessibilityRole={kind === 'radio' ? 'radio' : 'checkbox'}
      accessibilityState={{ checked: selected }}
      accessibilityLabel={label}
      onPress={onPress}
      style={{
        minHeight: TOUCH,
        flexDirection: 'row',
        alignItems: 'center',
        gap: space.md,
        borderWidth: 1,
        borderColor: selected ? colors.cyan : colors.border,
        backgroundColor: selected ? colors.surfaceAlt : colors.surface,
        borderRadius: radius.md,
        paddingHorizontal: space.md,
        marginBottom: space.sm,
      }}
    >
      <View
        style={{
          width: 20,
          height: 20,
          borderRadius: kind === 'radio' ? 10 : 4,
          borderWidth: 2,
          borderColor: selected ? colors.cyan : colors.textMuted,
          backgroundColor: selected ? colors.cyan : 'transparent',
        }}
      />
      <Text style={{ color: colors.text, fontSize: 16, flex: 1 }}>{label}</Text>
    </Pressable>
  );
}

function QuestionView({
  q,
  index,
  value,
  onChange,
  missing,
}: {
  q: AssessmentQuestion;
  index: number;
  value: AnswerValue | undefined;
  onChange: (v: AnswerValue) => void;
  missing: boolean;
}) {
  return (
    <Card style={missing ? { borderColor: colors.amber } : undefined}>
      <Body muted>
        Question {index + 1} · {q.points} {q.points === 1 ? 'point' : 'points'}
      </Body>
      <H2>{q.prompt}</H2>
      {q.type === 'single' &&
        (q.options ?? []).map((o, i) => (
          <Option key={i} kind="radio" label={o} selected={value === String(i)} onPress={() => onChange(String(i))} />
        ))}
      {q.type === 'multi' && (
        <>
          <Body muted style={{ marginBottom: space.sm }}>Select all that apply.</Body>
          {(q.options ?? []).map((o, i) => (
            <Option
              key={i}
              kind="check"
              label={o}
              selected={Array.isArray(value) && value.includes(String(i))}
              onPress={() => onChange(toggleMulti(value, String(i)))}
            />
          ))}
        </>
      )}
      {q.type === 'truefalse' && (
        <>
          <Option kind="radio" label="True" selected={value === true} onPress={() => onChange(true)} />
          <Option kind="radio" label="False" selected={value === false} onPress={() => onChange(false)} />
        </>
      )}
      {q.type === 'short' && (
        <Field label="Your answer" value={typeof value === 'string' ? value : ''} onChangeText={onChange} autoCapitalize="none" autoCorrect={false} />
      )}
      {missing && <Body style={{ color: colors.amber }}>Answer this question before submitting.</Body>}
    </Card>
  );
}

export default function AssessmentScreen() {
  const { key } = useLocalSearchParams<{ key: string }>();
  const { services, refreshMe } = useAuth();
  const router = useRouter();
  // Papers are never cached: attempts are limited and the server must stay the authority.
  const paper = useResource(null, () => services.assessment(String(key)));
  const [answers, setAnswers] = useState<AnswerMap>({});
  const [showMissing, setShowMissing] = useState(false);
  const [busy, setBusy] = useState(false);
  const [failure, setFailure] = useState<string | null>(null);
  const [result, setResult] = useState<SubmitAssessmentResponse | null>(null);

  const questions = paper.data?.questions ?? [];
  const missing = new Set(unansweredQuestions(questions, answers).map((q) => q.id));

  const submit = async () => {
    setFailure(null);
    if (missing.size > 0) {
      setShowMissing(true);
      return;
    }
    setBusy(true);
    try {
      const res = await services.submitAssessment(String(key), buildAnswerPayload(questions, answers));
      setResult(res);
      void refreshMe().catch(() => undefined); // certificate list is decided by the server
    } catch (e) {
      // Do NOT auto-retry a POST: the server counts attempts.
      if (e instanceof ApiError && e.isOffline) {
        setFailure('Could not reach the server. Your answers are still here; check your connection and press Submit again. The attempt only counts once the server receives it.');
      } else {
        setFailure(friendlyMessage(e));
      }
    } finally {
      setBusy(false);
    }
  };

  if (result) {
    return (
      <Screen edges={[]}>
        <H1>{result.passed ? 'Assessment passed' : 'Not passed this time'}</H1>
        <Card>
          <Badge text={result.passed ? 'PASSED' : 'NOT PASSED'} tone={result.passed ? 'good' : 'warn'} />
          <Text style={{ color: colors.text, fontSize: 40, fontWeight: '800', marginVertical: space.md }}>{result.score_percent}%</Text>
          <Body muted>Pass mark {result.pass_percent}%</Body>
          <Body muted>{attemptsLabel(result.attempts_used, result.attempts_allowed)}</Body>
        </Card>
        {result.certificate && (
          <Notice tone="info">The server issued a certificate: {result.certificate.programme}. Find it under Certificates.</Notice>
        )}
        {!result.passed && <Body muted>Scores are calculated by the server. Individual answers are not revealed.</Body>}
        <View style={{ height: space.lg }} />
        {result.certificate && <Button title="View certificates" onPress={() => router.replace('/(tabs)/certificates')} />}
        <Button title="Back to Academy" variant="secondary" onPress={() => router.replace('/(tabs)/academy')} />
      </Screen>
    );
  }

  return (
    <Screen edges={[]}>
      {paper.loading && <LoadingView label="Loading assessment…" />}
      {!paper.loading && paper.error && <ErrorView error={paper.error} onRetry={paper.reload} />}
      {paper.data && (
        <>
          <H1>{paper.data.title}</H1>
          <Body muted>
            Pass mark {paper.data.pass_percent}% · {paper.data.max_attempts === 0 ? 'unlimited attempts' : `${paper.data.max_attempts} attempts`}. The server scores your answers.
          </Body>
          <View style={{ height: space.lg }} />
          {failure && <Notice tone="bad">{failure}</Notice>}
          {questions.map((q, i) => (
            <QuestionView
              key={q.id}
              q={q}
              index={i}
              value={answers[String(q.id)]}
              onChange={(v) => setAnswers((a) => ({ ...a, [String(q.id)]: v }))}
              missing={showMissing && missing.has(q.id)}
            />
          ))}
          <Button title="Submit answers" onPress={submit} loading={busy} />
        </>
      )}
    </Screen>
  );
}
