/** True in a build for the online demo (VITE_DEMO=true). */
export const isDemo = import.meta.env.VITE_DEMO === 'true'

/** Filled in on the demo's login page; must match DemoSeeder.OwnerEmail in the API. */
export const demoEmail = isDemo ? 'eigenaar@demo.example' : ''

/** Dispatched when the demo server stops answering because it went to sleep. */
export const DEMO_ASLEEP_EVENT = 'mobilehomes:demo-asleep'

export function reportDemoAsleep() {
  if (isDemo) window.dispatchEvent(new Event(DEMO_ASLEEP_EVENT))
}
