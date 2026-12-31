// Extends app.json. Plain-HTTP traffic is allowed ONLY when building the internal `test` profile
// (ZD_ALLOW_CLEARTEXT=1, set in eas.json) so a test APK can talk to a LAN development server.
// Preview/production builds never enable it. Expo Go development does not need it.
module.exports = ({ config }) => {
  const plugins = [...(config.plugins ?? [])];
  if (process.env.ZD_ALLOW_CLEARTEXT === '1') {
    plugins.push(['expo-build-properties', { android: { usesCleartextTraffic: true } }]);
  }
  return { ...config, plugins };
};
