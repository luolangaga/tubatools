<template>
  <span class="site-favicon" :style="{ width: size + 'px', height: size + 'px' }">
    <img v-if="!failed" :src="currentSource" alt="" draggable="false" @error="onError" />
    <span v-else class="site-favicon-fallback">{{ letter }}</span>
  </span>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { faviconCandidates } from '../../services/data';

const props = withDefaults(defineProps<{ url: string; name: string; size?: number }>(), { size: 32 });

const failed = ref(false);
const index = ref(0);

const sources = computed(() => faviconCandidates(props.url));
const currentSource = computed(() => sources.value[index.value] ?? '');
const letter = computed(() => (props.name || '?').trim().charAt(0).toUpperCase());

watch(
  () => props.url,
  () => {
    failed.value = false;
    index.value = 0;
  }
);

function onError() {
  if (index.value < sources.value.length - 1) index.value += 1;
  else failed.value = true;
}
</script>
