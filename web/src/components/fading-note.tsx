"use client";

interface Props {
  text: string;
  className: string;
  /** Called once the note has gone; the owner then stops rendering it. Give the note a new `key` to restart it. */
  onExpire: () => void;
}

/** A status line that stays for about 4s, fades out (200ms) in CSS and then asks its owner to unmount it. */
export function FadingNote({ text, className, onExpire }: Props) {
  return (
    <p role="status" className={`${className} fading-note`} onAnimationEnd={onExpire}>
      {text}
    </p>
  );
}
