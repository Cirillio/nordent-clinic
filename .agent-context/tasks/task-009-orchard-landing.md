# Task 009 · Публикация первого экрана через Orchard Core

**TODO** · Отдельная задача для лендинга. Основание — [ADR-013](../general/03-architecture-decisions.md). Срок включения в MVP открыт.

Редактор клиники меняет заголовок, подзаголовок и фотографию на главной странице. Посетители видят последнюю опубликованную версию. Состав блоков и переход на /booking задаёт Nuxt.

## Implementation

1. Document the selected runtime, API, storage, editor permissions and cache refresh window. Run Orchard Core separately from Nordent.Api.
2. Define a LandingPage content type with a title, subtitle, image and alternative text. Use clearly labelled demo content from the [brand guidelines](../general/ui-kit/README.md).
3. Fetch published content on the Nuxt server with least privilege. Validate the response with Zod. Keep credentials server-side and render the fields through the existing design system.
4. Provide a local fallback for missing or unavailable content. Keep booking navigation usable. Keep pricing, scheduling and patient data outside Orchard.

## Acceptance

- Publish version A, save draft B and verify that an anonymous visitor still sees A in the initial HTML.
- Publish B and verify updated text and accessible media within the documented refresh window without a rebuild or redeploy.
- Verify that anonymous visitors cannot read drafts or publish changes. Inspect browser responses for credentials.
- Stop the CMS and verify that the page still renders and the booking link works. Check both themes and keyboard navigation.
