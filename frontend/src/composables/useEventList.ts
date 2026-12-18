import { onMounted, ref } from 'vue'
import { listPublicEvents, type EventListMode, type PublicEvent } from '@/api/events'

/**
 * Loads the upcoming or past events for a public page once it is mounted, with loading and error
 * state; `load()` retries. The backend already filters by Berlin time and sorts
 * (upcoming: soonest first, past: most recent first), so the pages only slice or filter further.
 */
export function useEventList(mode: EventListMode) {
  const events = ref<PublicEvent[]>([])
  const loading = ref(true)
  const failed = ref(false)

  async function load() {
    loading.value = true
    failed.value = false
    try {
      events.value = await listPublicEvents(mode)
    } catch {
      failed.value = true
    } finally {
      loading.value = false
    }
  }

  onMounted(load)

  return { events, loading, failed, load }
}
