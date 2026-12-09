import logoUrl from '@/assets/logo.webp';

export interface LogoProps {
  /** Diamètre en rem (le logo est rond). */
  size?: number;
  className?: string;
}

/**
 * Logo de Dragon's Keep. Décoratif (`alt=""`) : il accompagne toujours le nom écrit en toutes
 * lettres, qui donne seul le nom accessible du lien ou du titre (WCAG 1.1.1).
 */
export function Logo({ size = 3, className }: LogoProps) {
  return (
    <img
      src={logoUrl}
      alt=""
      width={256}
      height={256}
      className={['dk-logo', className].filter(Boolean).join(' ')}
      style={{ width: `${size}rem`, height: `${size}rem` }}
    />
  );
}
