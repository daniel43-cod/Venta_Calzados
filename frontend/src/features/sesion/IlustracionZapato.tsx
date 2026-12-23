/**
 * Zapato en línea dorada, del mismo trazo que los íconos de producto de los bocetos,
 * dentro de un aro con costura punteada. Decorativo: los lectores de pantalla lo ignoran.
 */
export function IlustracionZapato({ className = '' }: { className?: string }) {
  return (
    <svg aria-hidden="true" viewBox="0 0 120 120" fill="none" strokeLinecap="round" strokeLinejoin="round" className={className}>
      <circle cx="60" cy="60" r="57" stroke="#B8862B" strokeOpacity="0.55" strokeWidth="0.8" strokeDasharray="2.5 3.5" />
      <circle cx="60" cy="60" r="50" stroke="#E3C27F" strokeOpacity="0.12" strokeWidth="0.6" />
      <g transform="translate(18 26) scale(3.5)" stroke="#E3C27F">
        {/* Suela y cuerpo */}
        <path d="M2 17v-5l3.2-.6L7 8h3l3.6 4.3 6 1.2c1.4.3 2.4 1.4 2.4 2.7V17z" strokeWidth="0.32" />
        <path d="M2 17h20v1.6H2z" strokeWidth="0.32" />
        {/* Agujetas */}
        <path d="M9.6 10.6l1.6-.9M11 12.4l1.6-.9" strokeWidth="0.32" />
        {/* Costura */}
        <path
          d="M3 16.2v-3.4l2.8-.5L7.6 9h1.9l3.5 4.2 6.2 1.3c.9.2 1.6.9 1.8 1.7"
          stroke="#B8862B"
          strokeWidth="0.18"
          strokeDasharray="0.45 0.45"
        />
      </g>
    </svg>
  )
}
