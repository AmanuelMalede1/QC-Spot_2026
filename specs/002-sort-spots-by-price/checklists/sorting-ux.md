# Sorting, UX, and Feed Requirements Checklist: Sort Parking Spots by Price

**Purpose**: Review whether the sorting requirements are complete, clear, consistent, measurable, and traceable across the feature specification and implementation plan.
**Created**: 2026-11-06
**Feature**: [spec.md](../spec.md)

**Note**: This custom checklist is a reviewer-owned requirements-quality artifact. Checked items indicate that the requirement quality was reviewed and satisfied; they do not indicate implementation completion.

## Sort Options, Defaults, Fallbacks, and Availability

- [x] CHK001 [FR-001, FR-002, FR-003, FR-004, US1 Scenarios 1-3] The specification names all three user-visible choices—Closest first, Price low to high, and Price high to low—and defines the ordering direction for each.
- [x] CHK002 [FR-002, FR-006, US2 Scenarios 1-3, Edge Cases] The default behavior for a missing sort value and the fallback behavior for an unknown value are explicitly defined as closest-first, including the active control state for an unknown value.
- [x] CHK003 [FR-003, FR-004, FR-005, FR-014, US1 Scenario 4, Edge Cases] The price ordering rules are complete for both price directions: price is primary, walking distance is the first tie-breaker, game start time is the next tie-breaker, and listing ID is the final deterministic tie-breaker.
- [x] CHK004 [FR-010, FR-011, SC-005, Edge Cases] The requirements explicitly preserve existing availability filtering and the empty state regardless of the selected sort.

## Query String, Navigation, and Reservation State

- [x] CHK005 [FR-012, SC-007, Edge Cases] The specification defines the URL query string as the source of sort state and states that valid sort URLs can be reloaded or shared to reproduce the same order.
- [x] CHK006 [FR-016, SC-007, Edge Cases] The requirements explicitly state that the selected sort remains active after a reservation is submitted.
- [x] CHK007 [Plan Technical Context, Research: strongly typed sort enum] The plan provides a concrete, consistent mapping between `SpotSortOrder` values and query values: `Distance`/`distance`, `PriceLowToHigh`/`price-asc`, and `PriceHighToLow`/`price-desc`; missing and unknown values normalize to `Distance`.

## Form, Accessibility, and No-JavaScript Behavior

- [x] CHK008 [FR-001, FR-007, US1 Scenarios 5-6] The requirements specify a labeled select, clearly identify the active choice, and require a labeled Apply button rather than relying on an implicit or unlabeled submission control.
- [x] CHK009 [FR-013, SC-006, Edge Cases] The requirements explicitly require the Apply interaction to work without JavaScript and define that selecting an option alone does not submit the form.
- [x] CHK010 [FR-013, SC-006, Edge Cases] Keyboard behavior is stated clearly enough to establish that keyboard users can move through options without a reload before activating Apply.
- [x] CHK011 [FR-016, Edge Cases, Plan Summary] The plan and specification consistently identify the reservation hidden sort value as the mechanism for preserving the selected sort after the reservation flow.

## JSON Feed Contract

- [x] CHK012 [FR-008, FR-009, FR-015, US3 Scenario 4, SC-004, Edge Cases] The feed requirement is unambiguous: `/open-spots.json` ignores any sort query value and always remains closest-first; home-page sorting cannot alter its records, order, or contract.
- [x] CHK013 [FR-015, US3 Scenarios 1-4, Plan Constraints] The scope boundary is clear that the feed does not gain a sort option and that no new feed contract artifact is needed because the existing contract is unchanged.

## Traceability and Measurability

- [x] CHK014 [FR-001–FR-016, SC-001–SC-007, Edge Cases] Each checklist item identifies the functional requirement, success criterion, user scenario, edge case, or plan decision that it reviews; no item relies on an unreferenced implementation detail.
- [x] CHK015 [SC-001, SC-002, SC-003, SC-004, SC-005, SC-006, SC-007] The success criteria are measurable enough to evaluate requirements readiness: they cover all sort choices, tie-breakers, fallback behavior, feed preservation, empty-state preservation, no-JavaScript application, and URL-based repeatability.
- [x] CHK016 [Plan Constitution Check: I-V] The specification and plan are consistent with all five constitution principles: service ownership supports code quality, test-first delivery is explicit, feed regression coverage is planned, accessible no-JavaScript UX is specified, and bounded in-memory sorting addresses performance.

## Evaluation Summary

- **A-010 re-evaluation**: Re-evaluated all checklist items after the documentation remediations; the items remain satisfied, and the prior gaps are recorded below rather than being treated as implementation completion.
- **Passed**: CHK001–CHK016
- **Failed**: None
- **Gaps before remediation**: The prior review identified gaps in the exact `sort` query contract (A-003), specification approval status (A-009), explicit performance rationale (A-007), the unnecessary rendered-markup test/dependency path (A-008), availability and empty-state task coverage (A-001), reload and copied-URL checks (A-002), and the reservation browser-check split (A-011). It also identified task-order, feed-regression wording, interface-parallelism, and final build/test-order issues.
- **Remediated**: `spec.md` now defines and clarifies the `sort` parameter values and is Approved; `plan.md` records the small in-memory sort rationale, manual markup/accessibility verification, and the binding risk; `tasks.md` covers availability, URL repeatability, the binding defect, split reservation checks, baseline feed regression, corrected dependencies, and build-before-test validation. The checklist remains satisfied after re-evaluation.
