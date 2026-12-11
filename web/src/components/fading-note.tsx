"use client";

import { useEffect, useRef, useState } from "react";
import { prefersReducedMotion } from "@/lib/motion";

const VISIBLE_MS = 4000;
const FADE_MS = 200;

interface Props {
  text: string;
  className: string;
  /** Called once the note has gone; the owner then stops rendering it. Give the note a new `key` to restart it. */
  onExpire: () => void;
}

/** A status line that stays for about 4s, fades out (200ms) and then asks its owner to unmount it. */
export function FadingNote({ text, className, onExpire }: Props) {
  const [fading, setFading] = useState(false);
  const onExpireRef = useRef(onExpire);
  useEffect(() => {
    onExpireRef.current = onExpire;
  });

  useEffect(() => {
    let removal: ReturnType<typeof setTimeout> | undefined;
    const start = setTimeout(() => {
      if (prefersReducedMotion()) {
        onExpireRef.current();
        return;
      }
      setFading(true);
      removal = setTimeout(() => onExpireRef.current(), FADE_MS);
    }, VISIBLE_MS);
    return () => {
      clearTimeout(start);
      clearTimeout(removal);
    };
  }, []);

  return (
    <p role="status" className={`${className} transition-opacity duration-200 ease-out ${fading ? "opacity-0" : "opacity-100"}`}>
      {text}
    </p>
  );
}
