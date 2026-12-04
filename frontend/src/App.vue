<script setup lang="ts">
import { computed } from 'vue'
import { useRoute } from 'vue-router'
import AppHeader from './components/AppHeader.vue'
import AppFooter from './components/AppFooter.vue'

const route = useRoute()
// The admin area brings its own frame (AdminLayout) instead of the public header and footer
const publicFrame = computed(() => !route.meta.adminShell)
</script>

<template>
  <AppHeader v-if="publicFrame" />

  <RouterView />

  <AppFooter v-if="publicFrame" />
</template>
