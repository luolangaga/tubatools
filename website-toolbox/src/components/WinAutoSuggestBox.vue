<template>
  <!-- 对应官方 Microsoft.UI.Xaml.Controls.AutoSuggestBox（ref/microsoft-ui-xaml-main/controls/dev/AutoSuggestBox） -->
  <div
    ref="rootRef"
    class="win-auto-suggest-box"
    :class="{ 'is-suggestion-open-down': isOpen && openDirection === 'down', 'is-suggestion-open-up': isOpen && openDirection === 'up' }"
    :style="rootStyle">
    <div v-if="Header || $slots.header" class="win-asb-header">
      <slot name="header">{{ Header }}</slot>
    </div>

    <div ref="anchorRef" class="win-asb-anchor">
      <WinTextBox
        class="win-asb-textbox"
        :Text="currentText"
        :PlaceholderText="PlaceholderText"
        :IsEnabled="IsEnabled"
        :Description="''"
        :DesiredCandidateWindowAlignment="DesiredCandidateWindowAlignment"
        @update:Text="onTextInput"
        @GotFocus="onFocus"
        @LostFocus="onBlur"
        @keydown.capture="onKeydown"
        @TextCompositionStarted="onCompositionStart"
        @TextCompositionEnded="onCompositionEnd">
        <template #actions>
          <button
            v-if="QueryIcon"
            class="win-textbox-action-button win-textbox-action-query win-asb-query-button"
            type="button"
            :disabled="!IsEnabled"
            :aria-label="t('text.submit-query')"
            v-bind="{ 'tooltipservice.tooltip': t('text.submit-query') }"
            @pointerdown.prevent
            @click="submitQuery()">
            <span class="win-asb-icon">{{ resolvedQueryIcon }}</span>
          </button>
        </template>
      </WinTextBox>
    </div>

    <div v-if="Description || $slots.description" class="win-asb-description">
      <slot name="description">{{ Description }}</slot>
    </div>

    <Teleport to="body">
      <div
        v-if="isOpen && suggestionItems.length"
        ref="popupRef"
        class="win-asb-popup win-theme-scope"
        :class="[openDirection === 'up' ? 'opens-up' : 'opens-down', popupThemeClass]"
        :style="popupStyle"
        role="listbox">
        <WinScrollViewer
          class="win-asb-popup-scroll"
          VerticalScrollMode="Auto"
          VerticalScrollBarVisibility="Auto"
          HorizontalScrollMode="Disabled"
          HorizontalScrollBarVisibility="Disabled">
          <Transition name="asb-results" mode="out-in">
            <div :key="resultsKey" class="win-asb-results">
              <button
                v-for="(item, index) in suggestionItems"
                :key="`${getItemText(item)}-${index}`"
                class="win-asb-item"
                :class="{ 'is-highlighted': highlightedIndex === index, 'is-disabled': isNoResultsItem(item) }"
                type="button"
                role="option"
                :disabled="isNoResultsItem(item)"
                :aria-selected="highlightedIndex === index"
                @mouseenter="highlightedIndex = isNoResultsItem(item) ? highlightedIndex : index"
                @pointerdown.prevent
                @click="chooseSuggestion(index)">
                <span class="win-asb-item-title">{{ getItemText(item) }}</span>
                <span v-if="getItemSubtitle(item)" class="win-asb-item-subtitle">{{ getItemSubtitle(item) }}</span>
              </button>
            </div>
          </Transition>
        </WinScrollViewer>
      </div>
    </Teleport>
  </div>
</template>

<script setup lang="ts">
import { computed, inject, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { useI18n } from './i18n/index';
import type { ComputedRef, CSSProperties } from 'vue';
import WinScrollViewer from './WinScrollViewer.vue';
import WinTextBox from './WinTextBox.vue';
import { useFlyoutAnimation } from './useFlyoutAnimation';

const { t } = useI18n();

type Suggestion = string | number | Record<string, unknown>;
type TextChangedReason = 'UserInput' | 'ProgrammaticChange' | 'SuggestionChosen';

const props = withDefaults(defineProps<{
  Text?: string;
  PlaceholderText?: string;
  Header?: string;
  Description?: string;
  QueryIcon?: string;
  ItemsSource?: Suggestion[];
  TextMemberPath?: string;
  UpdateTextOnSelect?: boolean;
  IsSuggestionListOpen?: boolean;
  MaxSuggestionListHeight?: number | string;
  AutoMaximizeSuggestionArea?: boolean;
  DesiredCandidateWindowAlignment?: 'Default' | 'BottomEdge';
  LightDismissOverlayMode?: string;
  TextBoxStyle?: unknown | null;
  KeepInteriorCornersSquare?: boolean;
  IsEnabled?: boolean;
  Width?: number | string;
  OpenOnFocus?: boolean;
}>(), {
  Text: '',
  PlaceholderText: '',
  Header: '',
  Description: '',
  QueryIcon: '',
  ItemsSource: () => [],
  TextMemberPath: '',
  UpdateTextOnSelect: true,
  IsSuggestionListOpen: false,
  MaxSuggestionListHeight: 300,
  AutoMaximizeSuggestionArea: false,
  DesiredCandidateWindowAlignment: 'BottomEdge',
  LightDismissOverlayMode: 'Auto',
  TextBoxStyle: undefined,
  KeepInteriorCornersSquare: false,
  IsEnabled: true,
  Width: '',
  OpenOnFocus: true
});

const emit = defineEmits<{
  'update:Text': [value: string];
  'update:IsSuggestionListOpen': [value: boolean];
  TextChanged: [args: { Reason: TextChangedReason }];
  SuggestionChosen: [args: { SelectedItem: Suggestion }];
  QuerySubmitted: [args: { QueryText: string; ChosenSuggestion: Suggestion | null }];
}>();

const rootRef = ref<HTMLElement | null>(null);
const anchorRef = ref<HTMLElement | null>(null);
const popupRef = ref<HTMLElement | null>(null);
const localText = ref(props.Text);
const localOpen = ref(props.IsSuggestionListOpen);
const hasInputChangedAfterFocus = ref(false);
const highlightedIndex = ref(-1);
const resultsKey = ref(0);
const popupStyle = ref<CSSProperties & Record<string, string>>({});
const openDirection = ref<'up' | 'down'>('down');
const isComposing = ref(false);
const flyoutAnimation = useFlyoutAnimation(popupRef, {
  Origin: 'edge',
  Direction: () => (openDirection.value === 'up' ? 'bottom' : 'top'),
  StripSize: 32
});
const inheritedTheme = inject<ComputedRef<'light' | 'dark'> | null>('winuiTheme', null);
const anchorTheme = ref<'light' | 'dark' | ''>('');

const isOpen = computed(() => localOpen.value && props.IsEnabled);
const suggestionItems = computed(() => props.ItemsSource ?? []);
const currentText = computed(() => props.Text ?? localText.value);
const resolvedQueryIcon = computed(() => props.QueryIcon === 'Find' ? '\uE721' : props.QueryIcon);
const localizedNoResultsText = computed(() => t('text.no-results-found'));
const popupThemeClass = computed(() => {
  const theme = inheritedTheme?.value || anchorTheme.value;
  return theme === 'light' || theme === 'dark' ? `theme-${theme}` : '';
});
const rootStyle = computed<CSSProperties & Record<string, string | undefined>>(() => ({
  width: props.Width === '' ? undefined : typeof props.Width === 'number' ? `${props.Width}px` : props.Width,
  '--asb-input-bottom-radius': isOpen.value && openDirection.value === 'down' ? '0' : '4px'
}));

const getItemText = (item: Suggestion) => {
  if (item && typeof item === 'object') {
    const key = props.TextMemberPath || 'title';
    return String(item[key] ?? item.text ?? item.name ?? '');
  }
  return String(item ?? '');
};

const getItemSubtitle = (item: Suggestion) => {
  if (item && typeof item === 'object') return String(item.subtitle ?? '');
  return '';
};

let lastResultsSignature = '';
watch(() => suggestionItems.value.map((item) => getItemText(item)).join('|'), (signature) => {
  if (signature !== lastResultsSignature) {
    lastResultsSignature = signature;
    resultsKey.value += 1;
  }
}, { immediate: true });

const isNoResultsItem = (item: Suggestion) => {
  if (item && typeof item === 'object' && item.noResults === true) return true;
  const text = getItemText(item).trim();
  return text.toLowerCase() === 'no results found'
    || text === localizedNoResultsText.value.trim();
};

const selectableIndexes = computed(() => suggestionItems.value
  .map((item, index) => isNoResultsItem(item) ? -1 : index)
  .filter((index) => index >= 0));

const setOpen = async (value: boolean) => {
  const wasOpen = localOpen.value;
  const nextOpen = value && suggestionItems.value.length > 0;
  if (nextOpen) {
    highlightedIndex.value = -1;
    // 打开前先按当前锚点尺寸定位，弹层首帧就带正确宽度
    updatePopupPosition();
    localOpen.value = true;
    emit('update:IsSuggestionListOpen', true);
    await nextTick();
    // 弹层挂载后再校正一次位置/宽度
    updatePopupPosition();
    // 等样式真正刷到 DOM 再读取矩形，避免首次打开宽度不对
    await nextTick();
    // 展开动画只在弹层真正打开时播放；已打开后内容更新不重放。
    if (!wasOpen) flyoutAnimation.play();
  } else {
    localOpen.value = false;
    emit('update:IsSuggestionListOpen', false);
    flyoutAnimation.cancel();
  }
};

const onTextInput = (value: string) => {
  localText.value = value;
  emit('update:Text', value);
  emit('TextChanged', { Reason: 'UserInput' });
  const firstChangeAfterFocus = !hasInputChangedAfterFocus.value;
  hasInputChangedAfterFocus.value = true;
  // 默认聚焦即展开；OpenOnFocus=false 时只等聚焦后的第一次输入变更再展开。
  if (props.OpenOnFocus || firstChangeAfterFocus) {
    void setOpen(suggestionItems.value.length > 0);
  }
};

const onFocus = () => {
  hasInputChangedAfterFocus.value = false;
  if (props.OpenOnFocus && suggestionItems.value.length) void setOpen(true);
};

const onBlur = () => {
  hasInputChangedAfterFocus.value = false;
  isComposing.value = false;
  window.setTimeout(() => setOpen(false), 120);
};

const chooseSuggestion = (index: number) => {
  const item = suggestionItems.value[index];
  if (item === undefined || isNoResultsItem(item)) return;
  const text = getItemText(item);
  emit('SuggestionChosen', { SelectedItem: item });
  if (props.UpdateTextOnSelect) {
    localText.value = text;
    emit('update:Text', text);
    emit('TextChanged', { Reason: 'SuggestionChosen' });
  }
  submitQuery(item, text);
};

const submitQuery = (chosenSuggestion: Suggestion | null = null, queryText = currentText.value) => {
  emit('QuerySubmitted', { QueryText: queryText, ChosenSuggestion: chosenSuggestion });
  void setOpen(false);
};

const onKeydown = (event: KeyboardEvent) => {
  if (!isOpen.value || !suggestionItems.value.length) {
    if (event.key === 'Enter') submitQuery();
    return;
  }

  if (event.key === 'ArrowDown') {
    event.preventDefault();
    const indexes = selectableIndexes.value;
    const current = indexes.indexOf(highlightedIndex.value);
    highlightedIndex.value = indexes[Math.min(current + 1, indexes.length - 1)] ?? -1;
  } else if (event.key === 'ArrowUp') {
    event.preventDefault();
    const indexes = selectableIndexes.value;
    const current = indexes.indexOf(highlightedIndex.value);
    highlightedIndex.value = indexes[Math.max(current - 1, 0)] ?? -1;
  } else if (event.key === 'Enter') {
    event.preventDefault();
    highlightedIndex.value >= 0 ? chooseSuggestion(highlightedIndex.value) : submitQuery();
  } else if (event.key === 'Escape') {
    event.preventDefault();
    void setOpen(false);
  }
};

const resolveAnchorTheme = () => {
  const themeScope = rootRef.value?.closest('.theme-light, .theme-dark');
  if (themeScope?.classList.contains('theme-dark')) return 'dark';
  if (themeScope?.classList.contains('theme-light')) return 'light';
  return '';
};

const updatePopupPosition = () => {
  anchorTheme.value = resolveAnchorTheme();
  const textBoxBorder = anchorRef.value?.querySelector<HTMLElement>('.win-textbox-border');
  const rect = textBoxBorder?.getBoundingClientRect()
    ?? anchorRef.value?.getBoundingClientRect()
    ?? rootRef.value?.getBoundingClientRect();
  if (!rect) return;
  const visualViewport = window.visualViewport;
  const viewportTop = visualViewport?.offsetTop ?? 0;
  const viewportBottom = viewportTop + (visualViewport?.height ?? window.innerHeight);
  const maxHeight = typeof props.MaxSuggestionListHeight === 'number' ? props.MaxSuggestionListHeight : Number(props.MaxSuggestionListHeight) || 300;
  const alignCandidateWindowToBottom = isComposing.value && props.DesiredCandidateWindowAlignment === 'BottomEdge';
  const candidateWindowGap = alignCandidateWindowToBottom ? 40 : 0;
  const spaceBelow = viewportBottom - rect.bottom - candidateWindowGap - 8;
  const spaceAbove = rect.top - viewportTop - candidateWindowGap - 8;
  openDirection.value = alignCandidateWindowToBottom
    ? 'down'
    : (spaceBelow >= Math.min(maxHeight, 160) || spaceBelow >= spaceAbove ? 'down' : 'up');

  if (openDirection.value === 'up') {
    popupStyle.value = {
      left: `${rect.left}px`,
      bottom: `${window.innerHeight - rect.top + candidateWindowGap}px`,
      width: `${rect.width}px`,
      maxHeight: `${props.AutoMaximizeSuggestionArea ? Math.max(120, spaceAbove) : Math.min(maxHeight, Math.max(80, spaceAbove))}px`,
      '--asb-input-bottom-radius': '4px',
      '--asb-popup-radius': '8px 8px 0 0'
    };
    return;
  }

  popupStyle.value = {
    left: `${rect.left}px`,
    top: `${rect.bottom + candidateWindowGap}px`,
    width: `${rect.width}px`,
    maxHeight: `${props.AutoMaximizeSuggestionArea ? Math.max(120, spaceBelow) : Math.min(maxHeight, Math.max(80, spaceBelow))}px`,
    '--asb-input-bottom-radius': localOpen.value ? '0' : '4px',
    '--asb-popup-radius': '0 0 8px 8px'
  };
};

const onCompositionStart = () => {
  isComposing.value = true;
  if (isOpen.value) updatePopupPosition();
};

const onCompositionEnd = () => {
  isComposing.value = false;
  if (isOpen.value) requestAnimationFrame(updatePopupPosition);
};

const onDocumentPointerDown = (event: PointerEvent) => {
  const target = event.target as Node;
  if (rootRef.value?.contains(target) || popupRef.value?.contains(target)) return;
  void setOpen(false);
};

watch(() => props.Text, (value) => {
  localText.value = value ?? '';
  emit('TextChanged', { Reason: 'ProgrammaticChange' });
});

watch(() => props.IsSuggestionListOpen, (value) => setOpen(Boolean(value)));
watch(() => props.ItemsSource, () => {
  if (isOpen.value) void setOpen(suggestionItems.value.length > 0);
}, { deep: true });

onMounted(() => {
  document.addEventListener('pointerdown', onDocumentPointerDown);
  window.addEventListener('resize', updatePopupPosition);
  window.addEventListener('scroll', updatePopupPosition, true);
  window.visualViewport?.addEventListener('resize', updatePopupPosition);
  window.visualViewport?.addEventListener('scroll', updatePopupPosition);
});

onBeforeUnmount(() => {
  document.removeEventListener('pointerdown', onDocumentPointerDown);
  window.removeEventListener('resize', updatePopupPosition);
  window.removeEventListener('scroll', updatePopupPosition, true);
  window.visualViewport?.removeEventListener('resize', updatePopupPosition);
  window.visualViewport?.removeEventListener('scroll', updatePopupPosition);
});
</script>

<style scoped>
.win-auto-suggest-box {
  display: inline-flex;
  flex-direction: column;
  min-width: 64px;
}

.win-asb-header {
  margin-bottom: 8px;
  color: var(--text-primary);
  font-size: 14px;
  line-height: 20px;
}

.win-asb-anchor { display: flex; }

.win-asb-textbox {
  width: 100%;
}

.win-asb-query-button {
  display: grid;
  place-items: center;
}

.win-asb-textbox .win-textbox-delete-button {
  width: 40px;
  min-width: 40px;
  flex-basis: 40px;
}

.win-asb-textbox .win-textbox-delete-button-layout {
  inset: 4px;
}

.win-auto-suggest-box.is-suggestion-open-down .win-textbox-border,
.win-auto-suggest-box.is-suggestion-open-up .win-textbox-border {
  border-radius: 4px;
}

.win-auto-suggest-box.is-suggestion-open-down .win-textbox-border {
  border-bottom-left-radius: var(--asb-input-bottom-radius, 0);
  border-bottom-right-radius: var(--asb-input-bottom-radius, 0);
}

.win-auto-suggest-box.is-suggestion-open-up .win-textbox-border {
  border-top-left-radius: 0;
  border-top-right-radius: 0;
}

.win-asb-icon {
  font-size: 13px;
}

.win-asb-description {
  margin-top: 6px;
  color: var(--text-secondary);
  font-size: 12px;
  line-height: 16px;
}

.win-asb-popup {
  position: fixed;
  z-index: 1000;
  overflow: hidden;
  padding: 4px;
  box-sizing: border-box;
  --win-acrylic-fill: var(--flyout-background, var(--layer-fill-color-default));
  isolation: isolate;
  background: transparent;
  border: 1px solid var(--flyout-border, var(--surface-stroke-color-flyout, var(--card-stroke)));
  border-radius: var(--asb-popup-radius, 8px);
  box-shadow: 0 8px 16px rgba(0, 0, 0, 0.14);
  -webkit-backdrop-filter: var(--flyout-backdrop, blur(30px));
  backdrop-filter: var(--flyout-backdrop, blur(30px));
}

.win-asb-popup-scroll {
  width: 100%;
  max-height: inherit;
}

.win-asb-popup-scroll .win-scroll-viewer-viewport {
  height: auto;
  max-height: inherit;
}

.win-asb-popup-scroll .scroll-content {
  display: flex;
  flex-direction: column;
}

.win-asb-results {
  box-sizing: border-box;
  width: 100%;
  display: flex;
  flex-direction: column;
}

.asb-results-enter-from {
  opacity: 0;
  transform: translateY(8px);
}

.asb-results-enter-active {
  transition: opacity 150ms cubic-bezier(0.092, 1.003, 0.028, 0.997), transform 150ms cubic-bezier(0.092, 1.003, 0.028, 0.997);
}

.asb-results-leave-from {
  opacity: 1;
  transform: translateY(0);
}

.asb-results-leave-to {
  opacity: 0;
  transform: translateY(-4px);
}

.asb-results-leave-active {
  transition: opacity 120ms ease, transform 120ms ease;
}

.win-asb-item {
  width: 100%;
  min-height: 32px;
  padding: 6px 8px;
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 2px;
  border: 0;
  border-radius: 4px;
  background: transparent;
  color: var(--text-primary);
  cursor: pointer;
  font: inherit;
  text-align: left;
}

.win-asb-item:hover,
.win-asb-item.is-highlighted {
  background: var(--subtle-fill-color-secondary, var(--subtle-secondary));
}

.win-asb-item.is-disabled {
  color: var(--text-secondary);
  cursor: default;
}

.win-asb-item.is-disabled:hover {
  background: transparent;
}

.win-asb-item-subtitle {
  color: var(--text-secondary);
  font-size: 12px;
}
</style>
