<template>
  <div class="gallery-tool-item">
    <a
      class="gallery-tool-card"
      :href="tool.homepage"
      target="_blank"
      rel="noopener noreferrer"
      :data-tool-id="tool.id"
      :aria-label="`${tool.name}，打开官方网站`">
      <span class="gallery-tool-icon">
        <ToolIcon :tool="tool" :size="32" />
      </span>

      <span class="gallery-tool-body">
        <span class="gallery-tool-title">{{ tool.name }}</span>
        <span class="gallery-tool-desc">{{ tool.description }}</span>
      </span>

      <span class="gallery-tool-open icon" aria-hidden="true">&#xE8A7;</span>
    </a>

    <button
      type="button"
      class="gallery-tool-star icon"
      :class="{ 'is-on': favorite }"
      :title="favorite ? '取消收藏' : '收藏'"
      :aria-label="favorite ? '取消收藏' : '收藏'"
      @click="$emit('favorite', tool.id)"
      @keydown.enter.stop.prevent="$emit('favorite', tool.id)">
      {{ favorite ? '\uE735' : '\uE734' }}
    </button>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import ToolIcon from './ToolIcon.vue';
import type { ToolLink } from '../../services/data';
import { favoriteIds, isFavorite } from '../../services/favorites';

const props = defineProps<{ tool: ToolLink }>();
defineEmits<{ favorite: [id: string] }>();

const favorite = computed(() => {
  void favoriteIds.value.length;
  return isFavorite(props.tool.id);
});
</script>
