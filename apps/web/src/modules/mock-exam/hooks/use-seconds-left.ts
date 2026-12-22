import { useEffect, useState } from 'react'

const TICK = 1000

/** Counts from when the server answered, so a sleeping laptop catches up as soon as it wakes. */
export function useSecondsLeft(secondsLeft: number, receivedAt: number): number {
  const [now, setNow] = useState(receivedAt)

  useEffect(() => {
    setNow(Date.now())
    const interval = setInterval(() => setNow(Date.now()), TICK)
    return () => clearInterval(interval)
  }, [])

  return Math.max(0, Math.ceil(secondsLeft - Math.max(0, now - receivedAt) / TICK))
}
