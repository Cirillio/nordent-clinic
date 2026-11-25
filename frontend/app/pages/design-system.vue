<!-- Объединяет рабочие примеры компонентов в каталог для проверки системы. -->
<script setup lang="ts">
import { PhCalendar, PhClock, PhUser, PhPhone, PhMapPin, PhMagnifyingGlass } from '@phosphor-icons/vue'
import { CalendarDate, type DateValue } from '@internationalized/date'

const icons = [
  { label: 'Календарь', component: PhCalendar }, { label: 'Время', component: PhClock },
  { label: 'Врач', component: PhUser }, { label: 'Телефон', component: PhPhone },
  { label: 'Адрес', component: PhMapPin }, { label: 'Поиск', component: PhMagnifyingGlass }
]
const themes = ['Light', 'Dark', 'System'] as const
const theme = useCookie<typeof themes[number]>('nordent-theme', { default: () => 'System', sameSite: 'lax' })
const scheme = computed(() => theme.value === 'Dark' ? 'dark' : theme.value === 'Light' ? 'light' : 'light dark')
useHead({ title: 'Дизайн-система / NORDENT', htmlAttrs: { lang: 'ru' }, meta: [{ name: 'color-scheme', content: scheme }] })
const toast = ref(false)
const date = shallowRef<DateValue | undefined>(new CalendarDate(2026, 11, 26))
const stages = [
  { title: '3D-диагностика', text: 'КТ, фотопротокол и цифровой дизайн улыбки' },
  { title: 'Примерка макета', text: 'Проверка формы и посадки' },
  { title: 'Фиксация', text: 'Установка керамики под микроскопом' }
]
const tabs = ['Специалисты', 'Прайс под ключ', 'Этапы лечения']
const fees = [
  { name: '3D-диагностика', duration: '60 мин', price: '2 500 ₽' },
  { name: 'Керамический винир E-max', duration: '90 мин', price: '45 000 ₽' }
]
</script>

<template>
  <div class="spec-shell">
    <header class="topbar">
      <div class="brand-id"><span class="wordmark">NORDENT</span><span class="meta-label">UI Kit / v2.0 / Новосибирск</span></div>
      <div class="scheme-switch" role="group" aria-label="Тема оформления">
        <button v-for="mode in themes" :key="mode" type="button" :aria-pressed="theme === mode" @click="theme = mode">{{ mode }}</button>
      </div>
    </header>
    <main>
      <section class="spec-row" aria-labelledby="s-foundations">
        <div class="spec-index">
          <span class="spec-num">01 / Foundations</span>
          <h1 id="s-foundations" class="spec-name">Палитра и типографика</h1>
          <p class="spec-desc">Тёплый камень, чистые поверхности, угольный контраст и один природный акцент. Глубина строится линиями, без теней.</p>
        </div>

        <div class="spec-content">
          <div>
            <div class="sub-label">Цветовые токены</div>
            <div class="swatch-strip">
              <div class="swatch-cell" style="background:#F6F4F0; color:#161615;">
                <span>Stone 50</span>
                <span>#F6F4F0</span>
              </div>
              <div class="swatch-cell" style="background:#FFFFFF; color:#161615;">
                <span>Paper</span>
                <span>#FFFFFF</span>
              </div>
              <div class="swatch-cell" style="background:#1D3534; color:#FFFFFF;">
                <span>Deep Pine</span>
                <span>#1D3534</span>
              </div>
              <div class="swatch-cell" style="background:#161615; color:#FFFFFF;">
                <span>Ink</span>
                <span>#161615</span>
              </div>
              <div class="swatch-cell" style="background:#111110; color:#F2EFE9;">
                <span>Obsidian</span>
                <span>#111110</span>
              </div>
            </div>
          </div>

          <div>
            <div class="sub-label">Типографическая система (Cormorant Garamond + Onest)</div>
            <div class="type-table">
              <div class="type-row">
                <span class="text-muted">Display / 44px</span>
                <div class="t-display">Точная стоматология без лишнего шума</div>
              </div>
              <div class="type-row">
                <span class="text-muted">Heading / 22px</span>
                <div class="t-h2">3D-диагностика и фиксированный план лечения</div>
              </div>
              <div class="type-row">
                <span class="text-muted">Title / 16px</span>
                <div class="t-h3">Керамические виниры E-max под микроскопом</div>
              </div>
              <div class="type-row">
                <span class="text-muted">Body &amp; Figure</span>
                <div class="cluster" style="justify-content:space-between;">
                  <span class="text-muted">Приём строго по времени, своё КТ, опция лечения во сне.</span>
                  <span class="t-figure">45 000 ₽</span>
                </div>
              </div>
            </div>
          </div>
        </div>
      </section>
      <SpecSection id="actions" index="02 / Navigation" title="Действия и навигация" description="Приоритет действий, фильтры и переходы между разделами.">
        <div class="cluster">
          <NButton @click="toast = true">Показать уведомление</NButton>
          <NDialog trigger="Открыть диалог" title="Данные визита" description="3D-диагностика · 60 минут" />
          <NButton variant="ghost" @click="navigateTo('#forms')">К форме</NButton>
          <NButton variant="danger" @click="date = undefined">Снять выбор даты</NButton>
          <NButton disabled>Недоступно</NButton>
        </div>
        <div class="cluster"><NTag>Терапия</NTag><NTag>Ортопедия</NTag></div>
        <NBreadcrumbs :items="[{ label: 'Витрина', href: '#s-foundations' }, { label: 'Навигация' }]" />
        <NTabs :items="tabs" label="Информация о лечении">
          <template #default="{ item }">
            <div v-if="item === tabs[0]" class="cluster"><NAvatar name="Алексей Ковалёв" /><span>Алексей Ковалёв · ортопед</span></div>
            <NTable v-else-if="item === tabs[1]" caption="Стоимость услуг" :rows="fees" />
            <NTimeline v-else :items="stages" />
          </template>
        </NTabs>
      </SpecSection>
      <SpecSection id="forms" index="03 / Forms" title="Поля и выбор даты" description="Демонстрационная форма. Проверка имени после выхода из поля или отправки.">
        <div class="two-col"><SpecSearch /><SpecBooking /></div>
        <div class="surface-box">
          <NCalendar v-model="date" /><p class="text-muted mt-2" aria-live="polite">{{ date ? 'Выбрано · ' + date.toString() : 'Выберите дату' }}</p>
        </div>
      </SpecSection>
      <SpecSection id="overlays" index="04 / Overlays" title="Контекст и уведомления" description="Подробности услуги и план лечения доступны без перехода на другую страницу.">
        <div class="cluster">
          <NPopover label="Состав диагностики">КТ, фотопротокол и консультация врача.</NPopover>
          <NDrawer trigger="План лечения" title="План лечения" description="Три этапа реставрации"><NTimeline :items="stages" /></NDrawer>
        </div>
        <NNotice label="Инфо">План и стоимость согласуются до начала лечения.</NNotice>
        <NToast v-model:open="toast" title="Уведомление витрины" />
      </SpecSection>
      <!-- 05. DOMAIN COMPONENTS & SKELETON LOADERS -->
      <section id="s-domain" class="spec-row" aria-labelledby="s-domain-title">
        <div class="spec-index">
          <span class="spec-num">05 / Domain &amp; States</span>
          <h2 id="s-domain-title" class="spec-name">Доменные блоки и скелетон-лоадеры</h2>
          <p class="spec-desc">Список услуг вместо однотипных карточек, профиль врача с монограммой и состояния загрузки при запросах расписания.</p>
        </div>

        <div class="spec-content">
          <div class="editorial-grid">
            <!-- Services List -->
            <div>
              <div class="sub-label">Услуги с ценой под ключ</div>
              <div>
                <div class="service-row">
                  <div>
                    <h3 class="t-h3">Керамические виниры E-max</h3>
                    <span class="text-muted">Щадящая препаровка под микроскопом · 2 визита</span>
                  </div>
                  <div style="text-align:end;">
                    <div class="t-h3">45 000 ₽</div>
                    <span class="text-muted">за 1 единицу</span>
                  </div>
                </div>
                <div class="service-row">
                  <div>
                    <h3 class="t-h3">Имплантация с 3D-шаблоном</h3>
                    <span class="text-muted">Навигационная хирургия без разрезов · Straumann</span>
                  </div>
                  <div style="text-align:end;">
                    <div class="t-h3">от 52 000 ₽</div>
                    <span class="text-muted">под ключ</span>
                  </div>
                </div>
                <div class="service-row">
                  <div>
                    <h3 class="t-h3">Бережная гигиена GBT</h3>
                    <span class="text-muted">Тёплый ультразвук и мелкодисперсный AirFlow · 45 мин</span>
                  </div>
                  <div style="text-align:end;">
                    <div class="t-h3">7 900 ₽</div>
                    <span class="text-muted">фиксировано</span>
                  </div>
                </div>
              </div>
            </div>

            <!-- Doctor Card + Skeleton Loader -->
            <div class="spec-content" style="gap:1.25rem;">
              <div>
                <div class="sub-label">Профиль врача</div>
                <article class="doctor-panel">
                  <div class="doctor-monogram" aria-hidden="true">АК</div>
                  <div>
                    <h3 class="t-h3">Ковалёв Андрей Сергеевич</h3>
                    <div class="text-muted mb-1">Главврач / Ортопед-эстетист · стаж 14 лет</div>
                    <div class="cluster" style="justify-content:space-between; margin-block-start:0.75rem;">
                      <span class="status-line" style="color:var(--status-ok);"><span class="status-dot"></span>Сегодня 16:30</span>
                      <NButton variant="secondary" @click="navigateTo('#forms')">Выбрать окно</NButton>
                    </div>
                  </div>
                </article>
              </div>

              <div>
                <div class="sub-label">Skeleton Loader (загрузка расписания)</div>
                <div class="doctor-panel" role="status" aria-busy="true" aria-label="Загрузка профиля врача">
                  <div class="skel" style="inline-size:72px; block-size:88px;"></div>
                  <div style="display:grid; gap:0.55rem; align-content:center;">
                    <div class="skel" style="inline-size:68%; block-size:16px;"></div>
                    <div class="skel" style="inline-size:90%; block-size:13px;"></div>
                    <div class="skel" style="inline-size:44%; block-size:28px; margin-block-start:0.25rem;"></div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </section>


      <SpecSection id="states" index="06 / States" title="Состояния данных" description="Загрузка, конфликт при записи, временный сбой и пустое расписание.">
        <div class="two-col"><div class="surface-box"><NSkeleton label="Загружаем расписание" /></div>
          <NEmptyState title="Нет свободных окон" description="Выберите другую дату в календаре." /></div>
        <div class="two-col"><NErrorState :code="409" title="Слот уже занят" description="Выберите другое время визита." />
          <NErrorState :code="503" title="Расписание недоступно" description="Попробуйте проверить расписание позже." /></div>
      </SpecSection>
      <SpecSection id="media" index="07 / Media" title="Медиа и сравнение" description="Последовательность лечения, просмотр видео и сравнение результата.">
        <div class="two-col"><NCarousel :items="stages" label="Этапы реставрации" />
          <video class="kit-video" controls playsinline preload="metadata" aria-label="Видео без звука · три этапа реставрации" src="/media/stages.mp4" /></div>
          <!-- Avatars + Lists -->
          <div class="two-col">
            <div class="surface-box">
              <div class="sub-label">Аватарки юзеров и команды</div>
              <div class="cluster mb-1">
                <div class="avatar-u avatar-u--sm">АК</div>
                <div class="avatar-u">МС<span class="status-dot" title="Онлайн"></span></div>
                <div class="avatar-u avatar-u--lg">ЕВ</div>
              </div>
              <div class="cluster mt-2">
                <div class="avatar-group" role="group" aria-label="Команда врачей">
                  <div class="avatar-u">АК</div>
                  <div class="avatar-u">МС</div>
                  <div class="avatar-u">ЕВ</div>
                  <div class="avatar-u">+2</div>
                </div>
                <span class="text-muted">Консилиум по плану лечения</span>
              </div>
            </div>

            <div class="surface-box">
              <div class="sub-label">Списки (подготовка и этапы)</div>
              <div class="two-col" style="gap:1rem;">
                <ul class="nd-list nd-list--bullet">
                  <li>Снять украшения перед КТ</li>
                  <li>Не есть за 6 часов до седации</li>
                  <li>Взять паспорт на первый визит</li>
                </ul>
                <ol class="nd-list nd-list--ordered">
                  <li>3D-снимок и фотопротокол</li>
                  <li>Фиксированная смета</li>
                  <li>Лечение по графику</li>
                </ol>
              </div>
            </div>
          </div>


        <NBeforeAfter><template #before>До · исходный тон</template><template #after>После · реставрация</template></NBeforeAfter>
      </SpecSection>
      <SpecSection id="details" index="08 / Treatment" title="Детали визита" description="Стоимость, подготовка и прикрепление снимка.">
        <div class="cluster"><NTooltip label="КЛКТ">Конусно-лучевая компьютерная томография.</NTooltip><NTooltip label="E-max">Прессованная стеклокерамика с естественной прозрачностью эмали.</NTooltip></div>
        <div class="icon-grid"><div v-for="icon in icons" :key="icon.label" class="icon-cell"><component :is="icon.component" :size="24" aria-hidden="true" /><span>{{ icon.label }}</span></div></div>
        <NTable caption="Прайс под ключ" :rows="fees" />
        <div class="two-col"><NAccordion :items="[{ title: 'Что входит в диагностику?', text: stages[0]?.text ?? '' }, { title: 'Как приложить снимок?', text: 'Выберите файл или перетащите его в поле рядом.' }]" />
          <NDropzone /></div>
      </SpecSection>
    </main>
  </div>
</template>
