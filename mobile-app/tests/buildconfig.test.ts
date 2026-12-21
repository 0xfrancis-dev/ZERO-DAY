import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = join(__dirname, '..');
const appJson = JSON.parse(readFileSync(join(root, 'app.json'), 'utf8')) as { expo: Record<string, any> };
const eas = JSON.parse(readFileSync(join(root, 'eas.json'), 'utf8')) as { build: Record<string, { env?: Record<string, string> }> };
// eslint-disable-next-line @typescript-eslint/no-require-imports
const makeConfig = require(join(root, 'app.config.js')) as (ctx: { config: Record<string, any> }) => Record<string, any>;

const withEnv = <T>(value: string | undefined, fn: () => T): T => {
  const prev = process.env.ZD_ALLOW_CLEARTEXT;
  if (value === undefined) delete process.env.ZD_ALLOW_CLEARTEXT;
  else process.env.ZD_ALLOW_CLEARTEXT = value;
  try {
    return fn();
  } finally {
    if (prev === undefined) delete process.env.ZD_ALLOW_CLEARTEXT;
    else process.env.ZD_ALLOW_CLEARTEXT = prev;
  }
};

test('app.config.js keeps app.json untouched and adds NO cleartext plugin by default', () => {
  const out = withEnv(undefined, () => makeConfig({ config: appJson.expo }));
  assert.deepEqual(out.plugins, appJson.expo.plugins);
  assert.equal(out.name, 'ZERO//DAY');
  assert.equal(JSON.stringify(out).includes('usesCleartextTraffic'), false);
});

test('app.config.js enables cleartext only when ZD_ALLOW_CLEARTEXT=1, with the documented option name', () => {
  const out = withEnv('1', () => makeConfig({ config: appJson.expo }));
  assert.deepEqual(out.plugins.at(-1), ['expo-build-properties', { android: { usesCleartextTraffic: true } }]);
  assert.equal(out.plugins.length, appJson.expo.plugins.length + 1);
  // a value other than "1" must not enable it
  const off = withEnv('true', () => makeConfig({ config: appJson.expo }));
  assert.equal(off.plugins.length, appJson.expo.plugins.length);
});

test('app.config.js does not mutate the input config', () => {
  const before = JSON.stringify(appJson.expo);
  withEnv('1', () => makeConfig({ config: appJson.expo }));
  assert.equal(JSON.stringify(appJson.expo), before);
});

test('eas.json: only the internal test profile allows cleartext HTTP', () => {
  assert.equal(eas.build.test?.env?.ZD_ALLOW_CLEARTEXT, '1');
  assert.equal(eas.build.preview?.env?.ZD_ALLOW_CLEARTEXT, undefined);
  assert.equal(eas.build.production?.env?.ZD_ALLOW_CLEARTEXT, undefined);
  assert.match(eas.build.preview?.env?.EXPO_PUBLIC_API_BASE_URL ?? '', /^https:\/\//);
  assert.match(eas.build.production?.env?.EXPO_PUBLIC_API_BASE_URL ?? '', /^https:\/\//);
});

test('app.json references asset files that exist and no secrets', () => {
  for (const rel of [appJson.expo.icon, appJson.expo.splash.image, appJson.expo.android.adaptiveIcon.foregroundImage, appJson.expo.web.favicon]) {
    assert.ok(existsSync(join(root, rel)), `${rel} missing`);
  }
  assert.doesNotMatch(JSON.stringify(appJson) + JSON.stringify(eas), /secret|password|api[_-]?key|token/i);
});

test('package.json declares every package that app.config.js and the plugins list need', () => {
  const pkg = JSON.parse(readFileSync(join(root, 'package.json'), 'utf8')) as { dependencies: Record<string, string>; devDependencies: Record<string, string> };
  for (const dep of ['expo-build-properties', 'expo-router', 'expo-secure-store', '@expo/vector-icons']) assert.ok(pkg.dependencies[dep], dep);
  assert.ok(pkg.devDependencies['@types/node']);
});
