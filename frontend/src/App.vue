<script setup lang="ts">
import { computed, onBeforeUnmount, useTemplateRef, watch, type ComponentPublicInstance } from 'vue'
import { useRoute } from 'vue-router'
import AppHeader from './components/AppHeader.vue'
import AppFooter from './components/AppFooter.vue'
import AppBottomNav from './components/AppBottomNav.vue'
import CookieConsent from './components/CookieConsent.vue'

const route = useRoute()
// The admin area brings its own frame (AdminLayout) instead of the public header and footer
const publicFrame = computed(() => !route.meta.adminShell)

/*
 * The public header is sticky, so it would cover anything the browser scrolls to (anchor
 * links like /ueber-uns#print, focused fields). Its live height goes into --header-height,
 * which base.css uses as scroll-padding-top; the header wraps on phones, so it is measured.
 */
const header = useTemplateRef<ComponentPublicInstance>('header')
let headerObserver: ResizeObserver | undefined

watch(
  () => header.value?.$el as HTMLElement | undefined,
  (el) => {
    headerObserver?.disconnect()
    const root = document.documentElement
    if (!el) {
      root.style.removeProperty('--header-height')
      return
    }
    const update = () => root.style.setProperty('--header-height', `${el.offsetHeight}px`)
    update()
    if (typeof ResizeObserver !== 'undefined') {
      headerObserver = new ResizeObserver(update)
      headerObserver.observe(el)
    }
  },
  { immediate: true, flush: 'post' },
)

onBeforeUnmount(() => headerObserver?.disconnect())
</script>

<template>
  <AppHeader v-if="publicFrame" ref="header" />

  <RouterView />

  <AppFooter v-if="publicFrame" />

  <!-- Phones only: the main navigation as a bar at the bottom of the screen -->
  <AppBottomNav v-if="publicFrame" />

  <!-- Only the public pages embed external services; the admin area needs no consent -->
  <CookieConsent v-if="publicFrame" />
</template>
