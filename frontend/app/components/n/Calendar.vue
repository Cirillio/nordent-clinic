<!-- Предоставляет локализованную сетку дат с клавиатурной навигацией. -->
<script setup lang="ts">
import { CalendarRoot, CalendarHeader, CalendarPrev, CalendarHeading, CalendarNext, CalendarGrid, CalendarGridHead, CalendarGridRow, CalendarHeadCell, CalendarGridBody, CalendarCell, CalendarCellTrigger } from 'reka-ui'
import type { DateValue } from '@internationalized/date'
const date = defineModel<DateValue>()
</script>

<template>
  <CalendarRoot v-slot="{ grid, weekDays }" v-model="date" locale="ru-RU" :week-starts-on="1" weekday-format="short" aria-label="Дата визита">
    <CalendarHeader class="carousel-bar"><CalendarPrev class="btn btn-square" aria-label="Предыдущий месяц">‹</CalendarPrev><CalendarHeading /><CalendarNext class="btn btn-square" aria-label="Следующий месяц">›</CalendarNext></CalendarHeader>
    <CalendarGrid v-for="month in grid" :key="month.value.toString()" class="w-full">
      <CalendarGridHead><CalendarGridRow><CalendarHeadCell v-for="day in weekDays" :key="day" class="cal-head">{{ day }}</CalendarHeadCell></CalendarGridRow></CalendarGridHead>
      <CalendarGridBody><CalendarGridRow v-for="week in month.rows" :key="week[0]?.toString()">
        <CalendarCell v-for="day in week" :key="day.toString()" :date="day"><CalendarCellTrigger :day="day" :month="month.value" class="cal-day" /></CalendarCell>
      </CalendarGridRow></CalendarGridBody>
    </CalendarGrid>
  </CalendarRoot>
</template>
