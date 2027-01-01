/** Abstract character mark: initials inside a hexagon. Original artwork, no likenesses. */
export default function Monogram({ name, hue, size = 72 }) {
    const initials = name === 'GHOST' ? '?' : name.replace('Director ', '').split(' ').map((p) => p[0]).slice(0, 2).join('');
    return (
        <svg width={size} height={size} viewBox="0 0 80 80" role="img" aria-label={`${name} emblem`}>
            <defs><radialGradient id={`g-${initials}-${hue.slice(1)}`} cx="50%" cy="40%" r="70%"><stop offset="0" stopColor={hue} stopOpacity=".35" /><stop offset="1" stopColor="#050b16" /></radialGradient></defs>
            <polygon points="40,4 72,22 72,58 40,76 8,58 8,22" fill={`url(#g-${initials}-${hue.slice(1)})`} stroke={hue} strokeWidth="1.5" />
            <polygon points="40,12 65,26 65,54 40,68 15,54 15,26" fill="none" stroke={hue} strokeOpacity=".35" />
            <text x="40" y="49" textAnchor="middle" fontFamily="ui-monospace,monospace" fontWeight="700" fontSize="26" fill="#e6f6ff">{initials}</text>
        </svg>
    );
}
