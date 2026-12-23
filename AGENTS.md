# S&Wire development

## Architecture

- Never plan for backwards compatibility. S&Wire is in active development, and breaking changes are normal. Prioritize well-structured code and clear architecture. Do not retain obsolete behavior or add compatibility layers to preserve existing contraptions.

## Wiremod reference

- Ground every S&Wire component implementation, review and acceptance test in the original [Garry’s Mod Wiremod](https://github.com/wiremod/wire). It is the source of truth for behavior, defaults and player workflows.
- Implement components as in original Wiremod. Remove S&Wire-specific additions and differences, including extra ports, settings, behaviors and workflows. Only deviate when the user explicitly requests it or an s&box platform constraint requires it. Document unavoidable adaptations and keep the original behavior as close as possible. Give players named choices or pickers for predefined options.

## Component implementation and verification

During a large parity pass, work through one component at a time. Complete the following steps for each component before moving to the next.

1. **Read the upstream source.** Read the complete tool and entity implementations, including client and server code. Follow calls into shared helpers, base classes and effects. Record the upstream revision and relevant file paths so the comparison can be reproduced.
2. **Inventory behavior before coding.** Document inputs, outputs, defaults, placement, configuration, copying, wiring, interactions, timing, physics, sounds, visual effects and cleanup. Trace each player action and wire input through all observable consequences. For example, a turret shot includes a muzzle flash even when tracers are disabled.
3. **Define acceptance tests before implementation.** Derive expected results from the upstream inventory and documented platform constraints. Map each behavior to an automated test or a concrete in-game check. For a regression, reproduce the failure before fixing it when possible.
4. **Review the player experience.** Walk through placement, configuration and use from a new player’s perspective. Check every exposed setting, its initial value and what changes when a preset is selected. Use clear labels and named choices for predefined options. Players should never need to know internal asset paths or numeric IDs.
5. **Verify in game.** Run the automated checks and exercise the relevant workflows in Play. Inspect visual effects, listen to sounds, and check motion and multiplayer behavior where applicable. A passing test count alone cannot establish that the component looks, sounds or behaves correctly in game.
6. **Report parity against the inventory.** Distinguish verified matches, s&box adaptations, intentional differences, missing functionality and unverified behavior. Record what was actually tested and any blockers. Keep unresolved items visible and claim completeness only for behavior supported by evidence.
