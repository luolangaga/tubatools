<template>
  <span class="tool-icon" :class="[`is-${tool.kind}`, { 'has-image': showImage }]" :style="{ width: size + 'px', height: size + 'px' }">
    <img v-if="showImage" :src="imageSource" :alt="tool.name" draggable="false" @error="onImageError" />
    <img
      v-else-if="showBuiltinSvg"
      class="builtin-svg"
      :src="builtinSvgSource"
      :alt="tool.name"
      draggable="false"
      @error="builtinSvgFailed = true" />
    <span v-if="!showImage && !showBuiltinSvg" class="tool-icon-glyph icon" aria-hidden="true">{{ tool.glyph || '\uE8B7' }}</span>
  </span>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import type { ToolLink } from '../../services/data';

const props = withDefaults(
  defineProps<{
    tool: ToolLink;
    size?: number;
  }>(),
  { size: 40 }
);

const failed = ref(false);
const builtinSvgFailed = ref(false);

watch(
  () => props.tool.id,
  () => {
    failed.value = false;
    builtinSvgFailed.value = false;
  }
);

const showImage = computed(() => props.tool.kind === 'external' && Boolean(props.tool.icon) && !failed.value);
const imageSource = computed(() => props.tool.icon);

const builtinSvgName = computed(() => {
  const id = props.tool.builtinId ?? '';
  const aliases: Record<string, string> = {
    'volume-shader': 'volume-shader-test',
    'plugins': 'plugins',
    'official-websites': 'official-websites',
    'game-monitor-records': 'game-monitor-records'
  };
  return aliases[id] ?? id;
});
const builtinSvgSource = computed(() => `/assets/builtin/${builtinSvgName.value}.svg`);
const showBuiltinSvg = computed(
  () => props.tool.kind === 'builtin' && Boolean(builtinSvgName.value) && !builtinSvgFailed.value
);

function onImageError() {
  failed.value = true;
}
</script>
