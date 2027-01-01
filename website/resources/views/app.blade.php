<!DOCTYPE html>
<html lang="{{ str_replace('_', '-', app()->getLocale()) }}">
<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <meta name="theme-color" content="#050b16">
    <meta name="description" content="ZERO//DAY: learn cybersecurity by doing. Academy, simulated investigations, verifiable platform certificates and a portfolio you control.">
    <meta property="og:title" content="ZERO//DAY: Learn. Investigate. Defend. Advance.">
    <meta property="og:description" content="A connected cybersecurity learning ecosystem: Academy, mobile app and a first-person thriller game.">
    <meta property="og:type" content="website">
    <link rel="manifest" href="/manifest.webmanifest">
    <link rel="icon" href="/favicon.svg" type="image/svg+xml">
    <link rel="apple-touch-icon" href="/icons/apple-touch-icon.png">
    <meta name="apple-mobile-web-app-capable" content="yes">
    <meta name="mobile-web-app-capable" content="yes">
    <meta name="apple-mobile-web-app-status-bar-style" content="black-translucent">
    <title inertia>{{ config('app.name', 'ZERO//DAY') }}</title>
    @viteReactRefresh
    @vite(['resources/css/app.css', 'resources/js/app.jsx'])
    @inertiaHead
</head>
<body>
    @inertia
</body>
</html>
