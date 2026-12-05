# Scoring rubric and report format

## Scoring (homes and flats — out of 100)

| Area | Weight | Excellent | Good | Neutral | Weak | Severe |
|---|---|---|---|---|---|---|
| Main entrance (facing + pada + vedha) | 15 | 15 | 12 | 8 | 4 | 0 |
| North-East (open, light, no toilet/kitchen/stairs/load, no cut) | 15 | 15 | 12 | 8 | 4 | 0 |
| South-West (master bed, heavy, closed, no toilet/pit/entrance/cut) | 15 | 15 | 12 | 8 | 4 | 0 |
| Brahmasthan (centre open) | 10 | 10 | 8 | 5 | 3 | 0 |
| Shape, cuts & extensions | 10 | 10 | 8 | 5 | 3 | 0 |
| Kitchen (zone + stove/sink layout + cook facing) | 10 | 10 | 8 | 5 | 3 | 0 |
| Master bedroom (zone + bed position + head direction) | 8 | 8 | 6 | 4 | 2 | 0 |
| Toilets (all of them; worst one dominates) | 8 | 8 | 6 | 4 | 2 | 0 |
| Puja | 3 | 3 | 2 | 1.5 | 1 | 0 |
| Water, stairs, electricals, tanks, septic | 6 | 6 | 5 | 3 | 1.5 | 0 |

If an item doesn't exist (e.g. no puja room), give it the Neutral score and
say so. For plots (unbuilt), score shape/cuts, slope, roads/shoola, entrance
possibilities and surroundings, and design the ideal layout instead.

**For commercial premises**, replace Kitchen / Master bedroom / Puja with:
Owner's seat (10), Cash point & accounts (8), Function placement — sales NW,
stores SW, electricals SE, reception NE (3+); keep the rest.

Bands:
- **85–100** — Excellent. Minor polishing only.
- **70–84** — Good. A few targeted changes.
- **55–69** — Average. Several fixes; mostly T1–T3 achievable.
- **40–54** — Weak. Needs serious corrections; some T4.
- **< 40** — Poor. Major defects; consider structural changes or, if
  choosing, another property.

Always show the **current score** and the **expected score after the
recommended fixes** (realistic, with the T1–T3 fixes; and with T4–T5 if
relevant).

---

## Report format

Save as `vastu/reports/YYYY-MM-DD_<property-slug>.md`.

```markdown
---
property: <name / address-free description, e.g. "3BHK flat, 7th floor">
type: home | flat | villa | plot | office | shop | factory | other
facing: <direction + degrees, e.g. "East (88°)">
north_source: plan arrow | compass reading | satellite | assumed (conditional)
date: YYYY-MM-DD
score_now: <n>/100
score_after_fixes: <n>/100 (T1–T3) | <n>/100 (with T4–T5)
---

# Vastu report — <property>

## 1. Summary
- Verdict in 2–3 sentences (band + what defines this home).
- Top 3 strengths.
- Top 3 issues.
- Score now → after fixes.

## 2. Orientation
- How north was determined; tilt; facing; centre method; what was included
  in the footprint.
- Zone map (ASCII 3×3 with rooms written in each cell, and/or link to the
  annotated overlay image).

## 3. Zone-by-zone mapping
| Zone | What's there | Verdict | Why |
|---|---|---|---|
(all 8 directions + centre; add 16-zone detail where it changes the verdict)

## 4. Main entrance
- Facing, wall length, pada calculation, pada result, vedha check, verdict.

## 5. What's good ✅
Bullet list, each with the principle in one line.

## 6. What's bad ❌ (by severity)
### Severe
| Issue | Zone | Why it matters (traditional view) | Fix (tier) |
### Weak
| … |
### Minor / note only
| … |

## 7. Room-by-room
For each room: zone, verdict, internal layout check (bed/stove/desk/WC/
idol direction), specific fixes.

## 8. Action plan
### Do this week (free — T1/T2)
1. …
### Do this month (low cost — T3)
1. …
### If renovating (T4/T5)
1. …
### Optional traditional remedies (T6)
1. …

## 9. Corrected layout
ASCII diagram of the recommended room allocation (and, for plots, a full
suggested plan with zone allocation).

## 10. Notes & limits
- Assumptions made, things to confirm (e.g. "confirm bed direction in
  bedroom 2").
- Schools-differ notes where relevant.
- "Vastu is a traditional system; these are traditional associations, not
  guarantees. Structural/plumbing/electrical work needs licensed
  professionals and must follow building codes and society/landlord rules."
```

## Chat summary format (what to show the owner)

```
🧭 Facing: East (88°) · North from: plan arrow
📊 Vastu score: 61/100 (Average) → 78/100 after easy fixes

✅ What's good
- …

❌ What needs fixing (most important first)
1. [Severe] Toilet in North-East — … → Fix: …
2. …

🛠 Top 5 actions
1. (Free) …
…

🗺 Corrected layout
<ASCII grid>

Full report: vastu/reports/…
Want me to go deeper on any room, or check a revised plan?
```

## ASCII layout convention

```
                    N
   +-----------+-----------+-----------+
   | NW        | N         | NE        |
   | Guest bed | Living    | Puja +    |
   |           |           | open      |
   +-----------+-----------+-----------+
 W | W         | CENTRE    | E         | E
   | Kids bed  | (open     | Living /  |
   |           |  foyer)   | entrance  |
   +-----------+-----------+-----------+
   | SW        | S         | SE        |
   | Master    | Store /   | Kitchen   |
   | bedroom   | stairs    |           |
   +-----------+-----------+-----------+
                    S
```

Mark changes with `→` (e.g. `Toilet → Study`) and the main door with `[D]`.
