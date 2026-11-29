# Implementation Plan: Multi-Page Site Layout

**Branch**: `Site-Pages-maledeat` | **Date**: 2026-11-28 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/007-multi-page-site/spec.md`

## Summary

Split the single Home page into task pages:
- **Home**: games plus the listing form.
- **Find parking**: spots, reservations and neighborhood insights.
- **Cancel**
- **Rate**

Each page gets its own small page model and binds only its own form. A shared layout gives every page:
- a logo,
- a skip link,
- navigation with `aria-current`,
- a status-message partial,
- a footer.

The Privacy page gets real content. Five freely licensed photos are added. The theme colors are fixed to pass WCAG AA.

No business logic, data model or JSON contract changes.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**: ASP.NET Core Razor Pages, Bootstrap 5 (already bundled), jQuery validation (already bundled)

**Storage**: Unchanged (Azure SQL in production, in-memory store locally)

**Testing**: MSTest. Page-model unit tests use the existing `CreatePageModel` helper; markup tests read `.cshtml` files.

**Target Platform**: Azure App Service

**Project Type**: Web application (Razor Pages)

**Performance Goals**: Each page loads only the data it shows. Home no longer builds the filtered spot list or the neighborhood view, and Cancel and Rate load nothing. Images per page stay under 600 KB.

**Constraints**:
- XHTML-style well-formed markup (IS 7024 item 10).
- WCAG AA contrast.
- No new packages.
- No JSON or schema changes.

**Scale/Scope**: 4 page models (1 changed, 3 new), 6 Razor views, layout, CSS, 5 images, about 12 test files updated.

## Constitution Check

| Principle | How this plan complies |
|-----------|------------------------|
| I. Code Quality | Each page model has one responsibility. The cross-form `ClearOtherFormState` workaround is removed rather than carried over. Navigation links are defined once in `SiteNavigation`. |
| II. Test-First Delivery | New tests are written for each new page model, the legacy redirect, the listing redirect target, navigation and the privacy content before the views are finished. Existing tests are re-pointed to the page that now owns the behavior, with assertions unchanged. |
| III. Integration and Regression Coverage | Handler tests run through the real `QcSpotMarketplace` with the in-memory store. The `/OpenSpots` and neighborhood JSON tests stay untouched as regression checks. |
| IV. Consistent User Experience | The shared layout, `_StatusMessage` partial, the same validation summary on every form page, `aria-current`, a skip link, and contrast fixes. |
| V. Performance by Design | Pages query only what they render. Images are resized and compressed, lazy-loaded below the fold, and given explicit dimensions to avoid layout shift. |
| Additional Constraints | No new dependencies, no secrets, framework-safe output encoding (Razor), antiforgery on every form (Razor default). |

**Gate**: PASS, with no exceptions.

## Project Structure

### Documentation (this feature)

```text
specs/007-multi-page-site/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/page-routes.md
├── checklists/requirements.md
└── tasks.md
```

### Source Code

```text
QC Spot/
├── Pages/
│   ├── Index.cshtml(.cs)        # games + listing form; legacy query redirect
│   ├── Parking.cshtml(.cs)      # NEW: filter/sort, spots, reserve, neighborhood insights
│   ├── Cancel.cshtml(.cs)       # NEW
│   ├── Rate.cshtml(.cs)         # NEW
│   ├── Privacy.cshtml           # real content + photo credits
│   ├── SiteNavigation.cs        # NEW: ordered nav links
│   └── Shared/
│       ├── _Layout.cshtml       # logo, skip link, nav, footer
│       ├── _Layout.cshtml.css
│       └── _StatusMessage.cshtml # NEW
└── wwwroot/
    ├── css/site.css             # theme variables, hero, page banners, contrast fixes
    └── Images/*.jpg             # 5 new photos

QC Spot.Tests/
├── Pages/ (existing Index* tests re-pointed; new ParkingPageTests, CancelPageTests, RatePageTests, SiteLayoutTests, PrivacyPageTests)
└── Integration/ (ResponsivePageTests and TeamFilterPageTests re-pointed to Parking)
```

**Structure Decision**: Keep the single Razor Pages project, with one page per task, following the existing `Pages/` conventions.

## Complexity Tracking

None.
