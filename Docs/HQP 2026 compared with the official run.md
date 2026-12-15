# HQP 2026: Contest Log Analyzer 3.x compared with the official run

Completed 2026-12-15. Each QSO that one run accepted and the other rejected
is listed once, with the reason. Where Contest Log Analyzer 3.x was wrong it
was fixed (3.0.14); where it is more accurate than the official run, the
reason is given under **Why** and the status is **Settled**; a few wait for
the contest manager's decision.

## Results

- **81 QSOs** differ (80 found at first, and one that a fix during the review
  changed).
- **57 Settled:** Version 3.x is correct, for the reason under Why. Most are
  QSOs the official run accepted without finding them in the other station's
  log, or a location it took from the wrong side.
- **17 Fixed in 3.0.14:** Version 3.x was changed:
  - when nothing nearby decides an unchecked location, only QSOs in the same
    mode vote (D22, D81);
  - W1AW, W1AW/7, W1AW/KH7 and W1AW/KH6 are all good calls, per the contest
    manager, and KH7 covers all of Hawai'i (D37, D38, D40 to D42);
  - a contact logged again within three minutes with a different location
    or call is the correction, and the later entry is scored (D51);
  - a QSO in a mode the other station's log doesn't contain at all is
    judged as if that station sent no log (D59 to D62, D70 to D74, D77).
- **7 waiting for the contest manager**, in four questions:
  - W1AW/KH6 logs, and the benefit of the doubt for a station on the air from
    two districts (D33);
  - a location that changes partway through the contest (D48, D53, D54);
  - a clock or a typed hour a whole number of hours off (D56, D65, D66);
  - whether the last fix above is right (it is also asked for D59 to D62,
    D70 to D74 and D77, which are counted as Fixed).

## What is compared

- **Official run:** the run sent by the contest manager, made 2026-09-10 with
  the 2.x program: `Documents\Originals\HQP_2026\HQP_2026` (Report, Score and
  Working folders). Its scores are the published 2026 results.
- **Version 3.x:** 3.0.13, run 2026-12-14 at 16:28 on the same 218 logs:
  `Documents\HQP_2026`.
- **How:** every rejected QSO in each log's report (`Report\*.rpt`) in both
  runs, compared line for line. A dupe counts as rejected only on its
  "Duplicate match" line; the "First match" line is the QSO that counts. The
  official report shows two QSO lines for a wrong location (the QSO and the
  other station's); only the first is the reject.
- **Check:** for every log, the change in rejected QSOs found this way equals
  the change in valid QSOs in the two score files, so the list below is
  complete: **80 QSOs**, 28 rejected by the official run and accepted by
  3.0.13, 52 accepted by the official run and rejected by 3.0.13. Entries
  from D81 on are QSOs that a fix made during this review changed.
- **Not differences:** the official run wrote both WD6T logs to `WD6T.rpt`,
  so only the WD6T/KH6 (MAU) report survives there; 3.0.13 writes
  `WD6T-KH6.rpt` and `WD6T.rpt`. The WD6T/KH6 reports are compared with each
  other. The WD6T (CA) log has the same score in both runs (264).
- **Other side:** the nearest QSO with the two calls the other way round, on
  the same band, in the other station's log, with the time difference; or a
  note that it sent no log or has no such QSO within two hours. W1AW/KH6's
  only log is AD6E's check log (MAU, digital and CW).

## Note 1: the extra Hawai'i multiplier is no longer applied

The official run gave each Hawai'i station one extra multiplier for Hawai'i
itself. The manager dropped it for 2027 (2026-12-08), and Version 3.x no longer
applies it, so these 11 Hawai'i logs have one multiplier fewer than the
official results, whatever else differs: AH6HY, AH6K, KH6HAM, KH6KB, KH6ML,
KH6TU, KN6BAZ, WH6EY, WH6FBP, WH6R, WH7T. For KH6KB, KN6BAZ, WH6R and WH7T
it is the only difference.

**Status:** Settled (rule change).

## Note 2: scores

Score differences follow from the notes and the QSOs below and aren't
examined on their own. 48 of 218 scores differ (16 higher, 32 lower); the
table is at the end.

## How to read an entry

- **QSO:** the line as the station logged it.
- **Other side:** see "What is compared".
- **Official / 3.0.13:** accepted, or rejected with the reason its report
  gives.
- **Why:** which run is right and why, or what was changed in Version 3.x.
- **Status:** Settled (Version 3.x is correct, reason under Why), Fixed
  (Version 3.x was changed in 3.0.14; the commit is given), or Manager
  (waiting for the contest manager).

## A. W1AW/KH6 phone QSOs the official run rejected as dupes (20)

Summary: the official run treated a second QSO with W1AW/KH6 on the same band and mode as a dupe even when the district differs (the first QSO was with LHN, this one with MAU). Since 2026-12-11 the same call in a different Hawai'i district isn't a dupe (W1AW/KH6 was on the air from LHN and MAU at once), and since 3.0.13 the nearby vote accepts the MAU location.

### D1. AA6MU with W1AW/KH6, 20m PH 2026-08-23 1358

- **QSO:** `QSO: 14243 PH 2026-08-23 1358 AA6MU 599 CA W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 14228 PH 2026-08-23 0538 AA6MU 599 CA W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with AA6MU on 20m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The two
  QSOs are eight hours apart, with different W1AW/KH6 operators: LHN on
  14228 at 0538, MAU on 14243 at 1358. At 14243 that morning, every other
  station that worked W1AW/KH6 logged MAU: NQ4K 1305, K8SLH 1309, K6GHA
  1317, K9PW 1332, VE3CWU 1337, N9DEK 1402, W0PI 1406, and KN6VTC and N9PCS
  at the band edge. AD6E's check log has nothing on 20m then, so this was a
  MAU phone operator whose log wasn't sent. The same call in a different
  Hawai'i district isn't a dupe (rule since 2026-12-11), and the nearby vote
  accepts MAU.
- **Status:** Settled

### D2. AA7V with W1AW/KH6, 15m PH 2026-08-24 0129

- **QSO:** `QSO: 21267 PH 2026-08-24 0129 AA7V 599 AZ W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-22 2224 AA7V 599 AZ W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with AA7V on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO
  the official run called it a dupe of was with LHN on 21307 at 2224 on
  08-22, 27 hours earlier. This one is part of a MAU phone run on 21267 on
  08-24, from 0111 to 0245: 33 stations worked W1AW/KH6 there or at the
  band edge, and all logged MAU, except W6JPL and WA6OUD with HIL at 0140
  (D32, D34). Around AA7V's QSO: VE3WG 0118, WB4TDH 0119, K6GHA 0121, AJ4LN
  0125, N7EPD 0129, VE7CV 0131, W0PI 0131. AD6E's check log has nothing on
  15m then, so this was the MAU phone operator whose log wasn't sent. The
  same call in a different Hawai'i district isn't a dupe, and the nearby
  vote accepts MAU.
- **Status:** Settled

### D3. AJ4LN with W1AW/KH6, 15m PH 2026-08-24 0125

- **QSO:** `QSO: 21267 PH 2026-08-24 0125 AJ4LN 599 VA W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-23 0050 AJ4LN 599 VA W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with AJ4LN on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21307 at 0050 on 08-23. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: WB4TDH 0119, K6GHA 0121, VE9RLW 0121, N6TQ 0124, K6ICS 0125, N0JK 0126, AA7V 0129, N7EPD 0129, WB9HFK 0130, VE7CV 0131, W0PI 0131. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D4. K2AL with W1AW/KH6, 15m PH 2026-08-24 0148

- **QSO:** `QSO: 21267 PH 2026-08-24 0148 K2AL 599 NJ W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-22 2353 K2AL 599 NJ W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with K2AL on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21307 at 2353 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: K2YG 0142, N6RO 0147, W6ECK 0147. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D5. K2YG with W1AW/KH6, 15m PH 2026-08-24 0142

- **QSO:** `QSO: 21267 PH 2026-08-24 0142 K2YG 599 NJ W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-22 2346 K2YG 599 NJ W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with K2YG on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21307 at 2346 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: W6JPL 0140 (HIL), WA6OUD 0140 (HIL), N6RO 0147, W6ECK 0147, K2AL 0148. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D6. K6GHA with W1AW/KH6, 20m PH 2026-08-23 1317

- **QSO:** `QSO: 14243 PH 2026-08-23 1317 K6GHA 599 CA W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 14228 PH 2026-08-23 0520 K6GHA 599 CA W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with K6GHA on 20m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 14228 at 0520 on 08-23. This one is in the MAU phone run on 14243 on the morning of 08-23 described in D1 (1305 to 1406, everyone logged MAU; AD6E's check log has nothing on 20m then). Nearest: NQ4K 1305, K8SLH 1309, KN6VTC 1309 (band edge), K9PW 1332, all MAU. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D7. K6GHA with W1AW/KH6, 15m PH 2026-08-24 0121

- **QSO:** `QSO: 21267 PH 2026-08-24 0121 K6GHA 599 CA W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-22 2222 K6GHA 599 CA W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with K6GHA on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21307 at 2222 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: N6MU 0117, VE3WG 0118, WB4TDH 0119, VE9RLW 0121, N6TQ 0124, AJ4LN 0125, K6ICS 0125, N0JK 0126. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D8. K6ICS with W1AW/KH6, 15m PH 2026-08-24 0125

- **QSO:** `QSO: 21000 PH 2026-08-24 0125 K6ICS 599 CA W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21000 PH 2026-08-22 2327 K6ICS 599 CA W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with K6ICS on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21000 at 2327 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: WB4TDH 0119, K6GHA 0121, VE9RLW 0121, N6TQ 0124, AJ4LN 0125, N0JK 0126, AA7V 0129, N7EPD 0129, WB9HFK 0130, VE7CV 0131, W0PI 0131. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D9. KJ6MBW with W1AW/KH6, 15m PH 2026-08-24 0223

- **QSO:** `QSO: 21267 PH 2026-08-24 0223 KJ6MBW 599 CA W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-23 0008 KJ6MBW 599 CA W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with KJ6MBW on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21307 at 0008 on 08-23. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: K9PW 0217, KC7H 0224, W9QL 0225, KI0I 0226, NV4T 0226. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D10. KY7M with W1AW/KH6, 15m PH 2026-08-24 0214

- **QSO:** `QSO: 21267 PH 2026-08-24 0214 KY7M 599 AZ W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-22 2202 KY7M 599 AZ W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with KY7M on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21307 at 2202 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: N1SOH 0210, VA6RCN 0213, WA9LEY 0215, WA4LDU 0216, K9PW 0217. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D11. N6MU with W1AW/KH6, 15m PH 2026-08-24 0117

- **QSO:** `QSO: 21000 PH 2026-08-24 0117 N6MU 599 CA W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21000 PH 2026-08-22 2209 N6MU 599 CA W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with N6MU on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21000 at 2209 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: WA5LFD 0111, VE3WG 0118, WB4TDH 0119, K6GHA 0121, VE9RLW 0121. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D12. N6RO with W1AW/KH6, 15m PH 2026-08-24 0147

- **QSO:** `QSO: 21267 PH 2026-08-24 0147 N6RO 599 CA W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-22 2334 N6RO 599 CA W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with N6RO on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21307 at 2334 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: K2YG 0142, W6ECK 0147, K2AL 0148. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D13. N6TQ with W1AW/KH6, 15m PH 2026-08-24 0124

- **QSO:** `QSO: 21000 PH 2026-08-24 0124 N6TQ 599 CA W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21000 PH 2026-08-22 2341 N6TQ 599 CA W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with N6TQ on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21000 at 2341 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: VE3WG 0118, WB4TDH 0119, K6GHA 0121, VE9RLW 0121, AJ4LN 0125, K6ICS 0125, N0JK 0126, AA7V 0129, N7EPD 0129, WB9HFK 0130. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D14. N7EPD with W1AW/KH6, 15m PH 2026-08-24 0129

- **QSO:** `QSO: 21267 PH 2026-08-24 0129 N7EPD 599 WA W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-22 2233 N7EPD 599 WA W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with N7EPD on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21307 at 2233 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: N6TQ 0124, AJ4LN 0125, K6ICS 0125, N0JK 0126, AA7V 0129, WB9HFK 0130, VE7CV 0131, W0PI 0131. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D15. NV4T with W1AW/KH6, 15m PH 2026-08-24 0226

- **QSO:** `QSO: 21267 PH 2026-08-24 0226 NV4T 599 SC W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-22 2218 NV4T 599 SC W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with NV4T on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21307 at 2218 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: KJ6MBW 0223, KC7H 0224, W9QL 0225, KI0I 0226. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D16. W0PI with W1AW/KH6, 15m PH 2026-08-24 0131

- **QSO:** `QSO: 21267 PH 2026-08-24 0131 W0PI 599 MN W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-22 2349 W0PI 599 MN W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with W0PI on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21307 at 2349 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: AJ4LN 0125, K6ICS 0125, N0JK 0126, AA7V 0129, N7EPD 0129, WB9HFK 0130, VE7CV 0131. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D17. W9QL with W1AW/KH6, 15m PH 2026-08-24 0225

- **QSO:** `QSO: 21267 PH 2026-08-24 0225 W9QL 599 IL W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-22 2317 W9QL 599 IL W1AW/KH6 599 HON`
- **Other side:** (W1AW-KH6 log: no QSO with W9QL on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with HON on 21307 at 2317 on 08-22. That QSO was logged as HON, which both runs reject as a wrong district, so it doesn't count either way. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: KJ6MBW 0223, KC7H 0224, KI0I 0226, NV4T 0226. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D18. WA2JQK with W1AW/KH6, 15m PH 2026-08-23 0016

- **QSO:** `QSO: 21000 PH 2026-08-23 0016 WA2JQK 599 NY W1AW/KH6 599 LHN`
- **Official: a dupe of:** `QSO: 21000 PH 2026-08-22 1913 WA2JQK 599 NY W1AW/KH6 599 MAU`
- **Other side:** (W1AW-KH6 log: no QSO with WA2JQK on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct to accept it. It's the reverse of the others: the official run counted WA2JQK's MAU QSO at 1913 on 08-22 and rejected this LHN QSO as its dupe; this app does the opposite. This QSO, logged at the 21000 band edge at 0016 on 08-23, falls in an LHN phone run on 21307 from 2351 to 0031 where everyone logged LHN: VE3RGO 2351, K2AL 2353, JH7UJU 2358, K5CM and N5KW 0002, KJ6MBW 0008, KE8FT 0018, WA4LDU 0021, JE1LFX 0025, AA1AO 0031. A different district isn't a dupe, so it counts on its own. Whether the 1913 MAU QSO counts is D33.
- **Status:** Settled

### D19. WA4LDU with W1AW/KH6, 15m PH 2026-08-24 0216

- **QSO:** `QSO: 21267 PH 2026-08-24 0216 WA4LDU 599 SC W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21307 PH 2026-08-23 0021 WA4LDU 599 SC W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with WA4LDU on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21307 at 0021 on 08-23. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: N1SOH 0210, VA6RCN 0213, KY7M 0214, WA9LEY 0215, K9PW 0217. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

### D20. WA5LFD with W1AW/KH6, 15m PH 2026-08-24 0111

- **QSO:** `QSO: 21000 PH 2026-08-24 0111 WA5LFD 599 TX W1AW/KH6 599 MAU`
- **Official: a dupe of:** `QSO: 21000 PH 2026-08-22 2226 WA5LFD 599 TX W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with WA5LFD on 15m within 2 hours)
- **Official:** rejected as a dupe.
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct: it's a different station, not a dupe. The QSO the official run called it a dupe of was with LHN on 21000 at 2226 on 08-22. This one is in the same MAU phone run on 21267 on 08-24 as D2 (0111 to 0245, all MAU but W6JPL and WA6OUD; AD6E's check log has nothing on 15m then). Within six minutes: N6MU 0117. The same call in a different Hawai'i district isn't a dupe, and the nearby vote accepts MAU.
- **Status:** Settled

## B. W1AW/KH6: which district was worked (15)

Summary: W1AW/KH6 was on the air from LHN and MAU at once and only AD6E's MAU check log was sent. D21, D23, D24 and D26 to D30 are QSOs that are in AD6E's log with MAU: the official run rejected AD6E's side ("MAU --> LHN", by the whole-weekend vote); Version 3.x rejects the other station's side, which logged LHN. D22, D25 and D31 to D34 aren't in AD6E's log, so the nearby vote decides (see ContestNotes, "The entity vote looks at nearby QSOs first").

### D21. JE1LFX with W1AW/KH6, 20m DG 2026-08-23 0409

- **QSO:** `QSO: 14074 DG 2026-08-23 0409 JE1LFX 599 DX W1AW/KH6 599 LHN`
- **Other side:** `QSO: 14074 DG 2026-08-23 0409 W1AW/KH6 599 MAU JE1LFX 599 DX` [+0 min]
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - LHN --> MAU
- **Why:** Version 3.x is correct: JE1LFX worked the MAU station and logged the wrong district. AD6E's MAU check log has this QSO at the same minute on 14074 and shows it sent MAU. AD6E was running FT8 on 14080 and 14074 from 0346 to 0420 (about 50 QSOs), and every other station that logged W1AW/KH6 on 20m digital then logged MAU: KJ6MBW 0346, VE2GT 0356, WH6EY 0409, K6GHA 0409, N6RO 0410. JE1LFX had worked the LHN station four times before (CW and phone), which likely explains the LHN. Only 2 of the 18 digital QSOs with W1AW/KH6 in all logs say LHN. The other station's own log decides, so "LHN --> MAU" is right; the official run instead rejected AD6E's side (D27) by the whole-weekend vote.
- **Status:** Settled

### D22. JH7UJU with W1AW/KH6, 15m DG 2026-08-23 0714

- **QSO:** `QSO: 21075 DG 2026-08-23 0714 JH7UJU 599 DX W1AW/KH6 599 MAU`
- **Other side:** (W1AW-KH6 log: no QSO with JH7UJU on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - MAU --> LHN
- **Why:** The official run is right; the app was wrong and is fixed. AD6E's MAU check log doesn't have this QSO (AD6E ran digital only 0346-0420 and 1855-1959 on 08-23), and nobody else worked W1AW/KH6 on 15m between 0600 and 0830, so the nearby vote had nothing and the whole-weekend vote decided: all modes, LHN 232 to MAU 155. But all 18 digital QSOs with W1AW/KH6 in all logs were with MAU (16 logged MAU; the two logged LHN, D21 and D26, are in AD6E's log as MAU), and WH6EY worked a MAU digital operator at 0742 who isn't in AD6E's log either. The LHN operation didn't work digital. Fix: when the nearby vote doesn't decide, only QSOs in the same mode vote (every mode when there are no others in that mode); see ContestNotes, "The fallback entity vote counts the same mode". With it this QSO counts. The fix also rejects one QSO the official run accepted: D81.
- **Status:** Fixed in 5aacf22 (3.0.14)

### D23. K1GQ with W1AW/KH6, 15m CW 2026-08-22 2006

- **QSO:** `QSO: 21048 CW 2026-08-22 2006 K1GQ 599 NH W1AW/KH6 599 LHN`
- **Other side:** `QSO: 21048 CW 2026-08-22 2006 W1AW/KH6 599 MAU K1GQ 599 NH` [+0 min]
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - LHN --> MAU
- **Why:** Version 3.x is correct: K1GQ worked the MAU station and logged the wrong district. AD6E's MAU check log has K1GQ at 2006 on 21048, in a CW run from 2000 to about 2130 on 08-22, and shows it sent MAU. Everyone else who logged W1AW/KH6 on 15m CW from 2004 to 2020 logged MAU: K7GK 2004, K2YG and OM2VL 2005, KB4DE 2006, K3QP 2007, N6RO and N7IR 2008, and 21 more; on 15m CW from 1900 to 2130 it is 65 MAU to 2 LHN (K1GQ and K6ICS, D24, both in AD6E's log). K1GQ worked the LHN station three times later (2328, 0000, 0439), which may explain the LHN. The other station's own log decides; the official run rejected AD6E's side (D28) by the whole-weekend vote.
- **Status:** Settled

### D24. K6ICS with W1AW/KH6, 15m CW 2026-08-22 2047

- **QSO:** `QSO: 21000 CW 2026-08-22 2047 K6ICS 599 CA W1AW/KH6 599 LHN`
- **Other side:** `QSO: 21048 CW 2026-08-22 2048 W1AW/KH6 599 MAU K6ICS 599 CA` [+1 min]
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - LHN --> MAU
- **Why:** Version 3.x is correct: K6ICS worked the MAU station and logged the wrong district. AD6E's MAU check log has K6ICS at 2048 on 21048 (K6ICS logged 2047 at the band edge), in the same CW run as D23, and shows it sent MAU. Every other station that logged W1AW/KH6 on 15m CW from 2037 to 2059 logged MAU, 21 of them: NN3E and KF6NCX 2043, N3KI 2044, W7GF and EA4EM 2045, K5YX 2047, W9WE 2050, AA7V, VA3IJK and VE3RQ 2051, N7EPD 2052, and more. Five of K6ICS's seven QSOs with W1AW/KH6 were logged LHN, which may explain this one. The other station's own log decides; the official run rejected AD6E's side (D29) by the whole-weekend vote.
- **Status:** Settled

### D25. K6ICS with W1AW/KH6, 10m CW 2026-08-22 2156

- **QSO:** `QSO: 28000 CW 2026-08-22 2156 K6ICS 599 CA W1AW/KH6 599 MAU`
- **Other side:** (W1AW-KH6 log: no QSO with K6ICS on 10m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - MAU --> LHN
- **Why:** Version 3.x is correct: K6ICS worked the LHN station and logged the wrong district. AD6E's MAU check log has no 10m QSOs at all. At that time the LHN station was running CW on 28034: from 2150 to 2228, 23 other stations logged W1AW/KH6 there, all LHN: AA7V 2150, JE1LFX 2151, KA6BIM 2152, WA5LFD 2153, KY7M and N6RO 2154, JA6GCE 2158, N7EPD 2159, and more. K6ICS logged the 28000 band edge. On 10m CW over the whole contest it is 25 LHN to this one MAU. The nearby vote decides ("MAU --> LHN"); the official run accepted it.
- **Status:** Settled

### D26. KE8FT with W1AW/KH6, 15m DG 2026-08-23 1904

- **QSO:** `QSO: 21075 DG 2026-08-23 1904 KE8FT 599 CA W1AW/KH6 599 LHN`
- **Other side:** `QSO: 21074 DG 2026-08-23 1903 W1AW/KH6 599 MAU KE8FT 599 CA` [-1 min]
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - LHN --> MAU
- **Why:** Version 3.x is correct: KE8FT worked the MAU station and logged the wrong district. AD6E's MAU check log has KE8FT at 1903 on 21074 (KE8FT logged 1904 on 21075), in an FT8 run on 15m from 1855 to 1959 on 08-23 (57 QSOs), and shows it sent MAU. The other stations that logged W1AW/KH6 in that run logged MAU: KZ3P 1859, N5JDT 1909, K6GHA 1917, N7EPD 1918, KI0I 1919, AA1AO 1924, WH6EY 1927. KE8FT's three earlier QSOs with W1AW/KH6 were all phone with LHN, which likely explains it. Every W1AW/KH6 digital QSO was with MAU (see D22). The other station's own log decides; the official run rejected AD6E's side (D30) by the whole-weekend vote.
- **Status:** Settled

### D27. W1AW/KH6 (AD6E's check log) with JE1LFX, 20m DG 2026-08-23 0409

- **QSO:** `QSO: 14074 DG 2026-08-23 0409 W1AW/KH6 599 MAU JE1LFX 599 DX`
- **Other side:** `QSO: 14074 DG 2026-08-23 0409 JE1LFX 599 DX W1AW/KH6 599 LHN` [+0 min]
- **Official:** rejected. The entity is incorrect - MAU --> LHN
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct. This is AD6E's own record of the QSO in D21, and it shows the station sent MAU; the other station logged LHN, which is what's wrong (see D21). The official run rejected this side by its whole-weekend vote, which counts every W1AW/KH6 QSO in every log and doesn't look at what the station itself sent. AD6E's log is a check log, so this doesn't change any score.
- **Status:** Settled

### D28. W1AW/KH6 (AD6E's check log) with K1GQ, 15m CW 2026-08-22 2006

- **QSO:** `QSO: 21048 CW 2026-08-22 2006 W1AW/KH6 599 MAU K1GQ 599 NH`
- **Other side:** `QSO: 21048 CW 2026-08-22 2006 K1GQ 599 NH W1AW/KH6 599 LHN` [+0 min]
- **Official:** rejected. The entity is incorrect - MAU --> LHN
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct. This is AD6E's own record of the QSO in D23, and it shows the station sent MAU; the other station logged LHN, which is what's wrong (see D23). The official run rejected this side by its whole-weekend vote, which counts every W1AW/KH6 QSO in every log and doesn't look at what the station itself sent. AD6E's log is a check log, so this doesn't change any score.
- **Status:** Settled

### D29. W1AW/KH6 (AD6E's check log) with K6ICS, 15m CW 2026-08-22 2048

- **QSO:** `QSO: 21048 CW 2026-08-22 2048 W1AW/KH6 599 MAU K6ICS 599 CA`
- **Other side:** `QSO: 21000 CW 2026-08-22 2047 K6ICS 599 CA W1AW/KH6 599 LHN` [-1 min]
- **Official:** rejected. The entity is incorrect - MAU --> LHN
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct. This is AD6E's own record of the QSO in D24, and it shows the station sent MAU; the other station logged LHN, which is what's wrong (see D24). The official run rejected this side by its whole-weekend vote, which counts every W1AW/KH6 QSO in every log and doesn't look at what the station itself sent. AD6E's log is a check log, so this doesn't change any score.
- **Status:** Settled

### D30. W1AW/KH6 (AD6E's check log) with KE8FT, 15m DG 2026-08-23 1903

- **QSO:** `QSO: 21074 DG 2026-08-23 1903 W1AW/KH6 599 MAU KE8FT 599 CA`
- **Other side:** `QSO: 21075 DG 2026-08-23 1904 KE8FT 599 CA W1AW/KH6 599 LHN` [+1 min]
- **Official:** rejected. The entity is incorrect - MAU --> LHN
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct. This is AD6E's own record of the QSO in D26, and it shows the station sent MAU; the other station logged LHN, which is what's wrong (see D26). The official run rejected this side by its whole-weekend vote, which counts every W1AW/KH6 QSO in every log and doesn't look at what the station itself sent. AD6E's log is a check log, so this doesn't change any score.
- **Status:** Settled

### D31. W3KZX with W1AW/KH6, 15m PH 2026-08-22 2342

- **QSO:** `QSO: 21307 PH 2026-08-22 2342 W3KZX 599 MD W1AW/KH6 599 MAU`
- **Other side:** (W1AW-KH6 log: no QSO with W3KZX on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - MAU --> LHN
- **Why:** Version 3.x is correct, as far as the logs show: W3KZX worked the LHN station and logged the wrong district. AD6E's MAU check log has no phone QSOs at that time. On 21307 every other station that logged W1AW/KH6 from 2334 to 2353 logged LHN: N5GG and N6RO 2334, K9JK 2336, NO2C 2337 before W3KZX; K2YG 2346, W0PI 2349, VE3RGO 2351, K2AL 2353 after it. W3KZX logged MAU on 21307 at 2342, in the middle of that run. (N1LQ 2340, N6TQ 2341 and KN6OKY 2344, also LHN, logged the 21000 band edge.) The nearby vote rejects it ("MAU --> LHN"); the official run accepted it. This was the Mac developer's question; the Mac analyzer accepts it too (ContestNotes, "The entity vote looks at nearby QSOs first"), and the W1AW/KH6 logs are a question for the manager.
- **Status:** Settled

### D32. W6JPL with W1AW/KH6, 15m PH 2026-08-24 0140

- **QSO:** `QSO: 21000 PH 2026-08-24 0140 W6JPL 599 CA W1AW/KH6 599 HIL`
- **Other side:** (W1AW-KH6 log: no QSO with W6JPL on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - HIL --> MAU
- **Why:** Version 3.x is correct, as far as the logs show. W6JPL and WA6OUD are one household in Downey (W6JPL's log is operated by K6ICS) and logged the same W1AW/KH6 QSO at 0140, both at the 21000 band edge, both as HIL; nobody else ever logged W1AW/KH6 in HIL. At that time the MAU phone run on 21267 described in D2 was going on: WB9HFK 0130, VE7CV and W0PI 0131, K2YG 0142, W6ECK and N6RO 0147, K2AL 0148, all MAU, and AD6E's check log has no phone then. The nearby vote rejects HIL ("HIL --> MAU"); the official run accepted it. A guess at the HIL: W6JPL worked KH6KB, a HIL station, on 20m CW at 0131.
- **Status:** Settled

### D33. WA2JQK with W1AW/KH6, 15m PH 2026-08-22 1913

- **QSO:** `QSO: 21000 PH 2026-08-22 1913 WA2JQK 599 NY W1AW/KH6 599 MAU`
- **Other side:** `QSO: 21048 CW 2026-08-22 2030 W1AW/KH6 599 MAU WA2JQK 599 NY` [+77 min]
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - MAU --> LHN
- **Why:** The logs can't decide this one. It is the earliest W1AW/KH6 phone QSO in any log: nobody else logged W1AW/KH6 in any mode before 1945 (NH6Y, W1AW/7 in OR, a different operation), the next W1AW/KH6 phone QSO is N7NWL's at 2132 (LHN), and AD6E's MAU check log starts at 2004 on CW. With nothing nearby, the vote falls back to every W1AW/KH6 phone QSO in the contest, 82 LHN to 49 MAU, and rejects MAU; the official run accepted it. Neither district is shown to be wrong. WA2JQK's log has other problems: frequencies are band edges, and its 2030 QSO is logged on 40m while AD6E logged it on 15m (both runs reject that one). This is the case the second manager question covers: with no log and nothing nearby, should a QSO with a station on the air from two districts get the benefit of the doubt? If so, the fallback vote would accept any of that call's districts when nothing nearby decides.
- **Status:** Manager (ContestNotes, "Question for the HQP manager: W1AW/KH6 logs and the nearby vote", part b)

### D34. WA6OUD with W1AW/KH6, 15m PH 2026-08-24 0140

- **QSO:** `QSO: 21000 PH 2026-08-24 0140 WA6OUD 599 CA W1AW/KH6 599 HIL`
- **Other side:** (W1AW-KH6 log: no QSO with WA6OUD on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - HIL --> MAU
- **Why:** Version 3.x is correct, as far as the logs show. W6JPL and WA6OUD are one household in Downey (W6JPL's log is operated by K6ICS) and logged the same W1AW/KH6 QSO at 0140, both at the 21000 band edge, both as HIL; nobody else ever logged W1AW/KH6 in HIL. At that time the MAU phone run on 21267 described in D2 was going on: WB9HFK 0130, VE7CV and W0PI 0131, K2YG 0142, W6ECK and N6RO 0147, K2AL 0148, all MAU, and AD6E's check log has no phone then. The nearby vote rejects HIL ("HIL --> MAU"); the official run accepted it. A guess at the HIL: W6JPL worked KH6KB, a HIL station, on 20m CW at 0131.
- **Status:** Settled

### D81. IX1CKN with W1AW/KH6, 20m RY 2026-08-23 0743

Added 2026-12-15 by the D22 fix; not in the 3.0.13 run.

- **QSO:** `QSO: 14000 RY 2026-08-23 0743 IX1CKN 599 DX W1AW/KH6 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with IX1CKN on 20m within 2 hours)
- **Official:** accepted.
- **This app (after the D22 fix):** rejected. The entity is incorrect - LHN --> MAU
- **Why:** Version 3.x is correct, as far as the logs show. RTTY counts as digital. Every digital QSO with W1AW/KH6 was with the MAU station (see D22), and WH6EY, a Hawai'i station, worked W1AW/KH6 in MAU on 14080 FT8 at 0742, one minute earlier. IX1CKN had worked the LHN station on 20m phone at 0602, which likely explains the LHN. Its QSO is logged at the 14000 band edge, so the frequency doesn't help.
- **Status:** Settled

## C. Busted portable calls (W1AW/KH6 written another way) (8)

**Contest manager ruling (2026-12-15):** W1AW, W1AW/7, W1AW/KH7 and W1AW/KH6 are all good calls. W1AW was running several stations that weekend, some in Hawai'i and some on the mainland, which makes it an anomaly. KH7 now covers all of Hawai'i, not just Kure. The app was changed to follow the ruling (ContestNotes, "W1AW's calls are all good"): D37, D38, D40, D41 and D42 now count. W1AW/KH (D35) and the misspelled W1QW/KH6 (D36) and W6AW/KH6 (D39) aren't among the good forms.

### D35. AA1AO with W1AW/KH, 15m DG 2026-08-23 1924

- **QSO:** `QSO: 21075 DG 2026-08-23 1924 AA1AO 599 OR W1AW/KH 599 MAU`
- **Other side:** `QSO: 21074 DG 2026-08-23 1925 W1AW/KH6 599 MAU AA1AO 599 OR` [+1 min]
- **Official:** accepted.
- **3.0.13:** rejected. This QSO is not in the other operators log or the call may be busted: W1AW/KH --> W1AW/KH6
- **Why:** Version 3.x is correct: it's a busted call. AA1AO logged W1AW/KH, which isn't one of W1AW's good forms (W1AW, W1AW/7, W1AW/KH7, W1AW/KH6, per the manager), and the manager's own bad call list has W1AW/KH --> W1AW/KH6. The QSO itself happened: AD6E's MAU check log has AA1AO at 1925 on 21074, and the district matches, but the call was copied wrong, so AA1AO doesn't get it. Its other W1AW/KH6 QSO (LHN, 21307 at 0031) counts in both runs.
- **Status:** Settled

### D36. AC7RX with W1QW/KH6, 15m CW 2026-08-22 2021

- **QSO:** `QSO: 21048 CW 2026-08-22 2021 AC7RX 599 WA W1QW/KH6 599 MAU`
- **Other side:** (no log from W1QW/KH6)
- **Official:** accepted.
- **3.0.13:** rejected. This QSO is not in the other operators log or the call may be busted: W1QW/KH6 --> W1AW/KH6
- **Why:** Version 3.x is correct: it's a busted call. The QSO did happen. AD6E's MAU check log has AC7RX at 2021 on 21048, and 30 other stations logged W1AW/KH6 MAU on 21048 between 2012 and 2031. But AC7RX copied W1QW, not W1AW. That isn't one of W1AW's good forms (group C note), and W1QW/KH6 --> W1AW/KH6 is on the manager's own bad call list. AC7RX's other W1AW/KH6 QSO (20m PH at 0520, LHN) is logged correctly.
- **Status:** Settled

### D37. AH6K with W1AW/7, 15m PH 2026-08-22 2344

- **QSO:** `QSO: 21297 PH 2026-08-22 2344 AH6K 599 KAU W1AW/7 599 MAU`
- **Other side:** (W1AW-KH6 log: no QSO with AH6K on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. This QSO is not in the other operators log or the call may be busted: W1AW/7 --> W1AW/KH6
- **Why:** The official run is right: per the contest manager, this form of W1AW's call is good, not busted (group C note). The app was changed and now accepts it; the location is checked as usual (W1AW/7 QSOs are compared only with each other: W1AW/7 was a separate station, on 21297).
- **Status:** Fixed in 61058fe (3.0.14): the manager's ruling on W1AW's calls (group C note).

### D38. K6FA with W1AW/KH7, 40m CW 2026-08-23 0556

- **QSO:** `QSO: 7031 CW 2026-08-23 0556 K6FA 599 CA W1AW/KH7 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with K6FA on 40m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. This QSO is not in the other operators log or the call may be busted: W1AW/KH7 --> W1AW/KH6
- **Why:** The official run is right: per the contest manager, this form of W1AW's call is good, not busted (group C note). The app was changed and now accepts it; the location is checked as usual (W1AW/KH7 is read as W1AW/KH6).
- **Status:** Fixed in 61058fe (3.0.14): the manager's ruling on W1AW's calls (group C note).

### D39. NO5Z with W6AW/KH6, 15m CW 2026-08-22 2059

- **QSO:** `QSO: 21048 CW 2026-08-22 2059 NO5Z 599 NM W6AW/KH6 599 MAU`
- **Other side:** (no log from W6AW/KH6)
- **Official:** accepted.
- **3.0.13:** rejected. This QSO is not in the other operators log or the call may be busted: W6AW/KH6 --> W1AW/KH6
- **Why:** Version 3.x is correct: it's a busted call, the same case as D36. The QSO did happen. AD6E's MAU check log has NO5Z at 2059 on 21048, and the 11 other W1AW QSOs on 15m within ten minutes are all MAU. But NO5Z copied W6AW, not W1AW. That isn't one of W1AW's good forms (group C note), and W6AW/KH6 --> W1AW/KH6 is on the manager's own bad call list. This is NO5Z's only QSO with W1AW.
- **Status:** Settled

### D40. W5RAW with W1AW, 15m PH 2026-08-22 2225

- **QSO:** `QSO: 21307 PH 2026-08-22 2225 W5RAW 599 TX W1AW 599 LHN`
- **Other side:** (W1AW-KH6 log: no QSO with W5RAW on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. This QSO is not in the other operators log or the call may be busted: W1AW --> W1AW/KH6
- **Why:** The official run is right: per the contest manager, this form of W1AW's call is good, not busted (group C note). The app was changed and now accepts it; the location is checked as usual (plain W1AW logged LHN at 2225 in the LHN run on 21307).
- **Status:** Fixed in 61058fe (3.0.14): the manager's ruling on W1AW's calls (group C note).

### D41. WH6EY with W1AW/7, 10m DG 2026-08-23 2317

- **QSO:** `QSO: 28074 DG 2026-08-23 2317 WH6EY 599 KAU W1AW/7 599 MAU`
- **Other side:** (W1AW-KH6 log: no QSO with WH6EY on 10m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. This QSO is not in the other operators log or the call may be busted: W1AW/7 --> W1AW/KH6
- **Why:** The official run is right: per the contest manager, this form of W1AW's call is good, not busted (group C note). The app was changed and now accepts it; the location is checked as usual (W1AW/7 QSOs are compared only with each other: W1AW/7 was a separate station; this one was on 10m FT8).
- **Status:** Fixed in 61058fe (3.0.14): the manager's ruling on W1AW's calls (group C note).

### D42. WH6FBP with W1AW/7, 15m PH 2026-08-22 2105

- **QSO:** `QSO: 21297 PH 2026-08-22 2105 WH6FBP 599 KAU W1AW/7 599 MAU`
- **Other side:** (W1AW-KH6 log: no QSO with WH6FBP on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. This QSO is not in the other operators log or the call may be busted: W1AW/7 --> W1AW/KH6
- **Why:** The official run is right: per the contest manager, this form of W1AW's call is good, not busted (group C note). The app was changed and now accepts it; the location is checked as usual (W1AW/7 QSOs are compared only with each other: W1AW/7 was a separate station, on 21297).
- **Status:** Fixed in 61058fe (3.0.14): the manager's ruling on W1AW's calls (group C note).

## D. Locations checked against the other station's log or the call's other QSOs (12)

Summary: a location is checked against what the other station sent in its own log when the QSO is in it (D43, D44, D46, D49, D52); the official run sometimes took the other side instead. Otherwise the call's other QSOs decide (D45, D47, D50). D51 was fixed (a quick re-log is the correction), and D48, D53 and D54 (AH6WP logged as HIL before anyone logged KON) wait for the manager.

### D43. AA7V with AH6HY, 20m DG 2026-08-24 0125

- **QSO:** `QSO: 14074 DG 2026-08-24 0125 AA7V 599 AZ AH6HY 599 HON`
- **Other side:** `QSO: 14000 DG 2026-08-24 0124 AH6HY 599 PRL AA7V 599 AZ` [-1 min]
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - HON --> PRL
- **Why:** Version 3.x is correct. PRL (Pearl City, O'ahu) is a Hawai'i district, and AH6HY sent PRL in all 86 of its QSOs, this one included, so what AA7V logged (HON) is wrong. The official run went the other way for this QSO and rejected AH6HY's side instead (D44). But for the same kind of mismatch two minutes later, K2AL's HON at 0205 against AH6HY's PRL at 0204, it rejected K2AL's side, as this app does. So the official run was inconsistent here; this app always takes the station's own log for the location it sent. Many stations logged AH6HY wrong: 17 logged HI and 4 logged HON, and both runs reject those.
- **Status:** Settled

### D44. AH6HY with AA7V, 20m DG 2026-08-24 0124

- **QSO:** `QSO: 14000 DG 2026-08-24 0124 AH6HY 599 PRL AA7V 599 AZ`
- **Other side:** `QSO: 14074 DG 2026-08-24 0125 AA7V 599 AZ AH6HY 599 HON` [+1 min]
- **Official:** rejected. The entity is incorrect - PRL --> HON
- **3.0.13:** accepted.
- **Why:** This is the other side of D43. AH6HY logged what it sent (PRL) and AA7V copied it wrong, so AH6HY keeps the QSO and AA7V loses it. The official run rejected AH6HY's side here, but not in the same case with K2AL at 0204 (see D43).
- **Status:** Settled

### D45. AH7RF with AJ2Y, 20m CW 2026-08-24 0248

- **QSO:** `QSO: 14025 CW 2026-08-24 0248 AH7RF 599 KOH AJ2Y 599 OH`
- **Other side:** (no log from AJ2Y)
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - OH --> GA
- **Why:** Version 3.x is correct. AJ2Y sent no log, and nobody else worked AJ2Y on the same band within ten minutes, so the whole contest votes. Three different stations logged GA: KH6TU (08-22 2206, 10m), WH7T (08-22 2255, 15m) and WH6R (08-24 0254, 15m, six minutes after this QSO). Only AH7RF logged OH, in both of its AJ2Y QSOs (this one and D47), so it is one station against three. AH7RF most likely put the same wrong state in both, perhaps from a call history or lookup. The official run accepted both without a check.
- **Status:** Settled

### D46. AH7RF with KN6BAZ/KH6, 20m CW 2026-08-22 2212

- **QSO:** `QSO: 14046 CW 2026-08-22 2212 AH7RF 599 KOH KN6BAZ/KH6 599 KOH`
- **Other side:** `QSO: 14046 CW 2026-08-22 2213 KN6BAZ/KH6 599 KOH AH7RF 599 KOH` [+1 min]
- **Official:** rejected. The entity is incorrect - KOH --> CA
- **3.0.13:** accepted.
- **Why:** Version 3.x is correct. KN6BAZ/KH6 sent a log (CALLSIGN: KN6BAZ/KH6, LOCATION: KOH), and it has this QSO a minute later with KOH sent, so AH7RF logged the location correctly. The official run seems to have judged KN6BAZ by its home call (CA) and not matched the /KH6 log, but it contradicts itself: it scored KN6BAZ's own log as KOH, a golden log with this QSO in it. KN6BAZ/KH6's other QSO, with JA6GCE, was logged HIL, and both runs reject it.
- **Status:** Settled

### D47. AH7RF with AJ2Y, 15m CW 2026-08-24 0229

- **QSO:** `QSO: 21041 CW 2026-08-24 0229 AH7RF 599 KOH AJ2Y 599 OH`
- **Other side:** (no log from AJ2Y)
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - OH --> GA
- **Why:** The same as D45, AH7RF's other QSO with AJ2Y, 19 minutes earlier: three stations logged AJ2Y as GA, and only AH7RF logged OH.
- **Status:** Settled

### D48. K6GHA with AH6WP, 20m CW 2026-08-23 2356

- **QSO:** `QSO: 14047 CW 2026-08-23 2356 K6GHA 599 CA AH6WP 599 HIL`
- **Other side:** (no log from AH6WP)
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - HIL --> KON
- **Why:** The logs show a time pattern that the app doesn't account for. AH6WP sent no log. Every HIL logged for it comes before the first KON, from two different stations (KY7M at 08-23 0243 PH and 2339 CW, K6GHA at 2356 CW), and from AA6MU at 2359 on, 14 stations logged KON on 20m CW and none logged HIL. That looks as if AH6WP sent HIL at first and then switched to KON (both Big Island districts). The app treats a station as being in one location all weekend: only one QSO falls within ten minutes of this one (AA6MU's KON at 2359), which isn't enough to decide, so the whole contest votes, KON wins, and the Hawaii call list also says KON. The official run accepted the three HIL QSOs (this one, D53 and D54).
- **Status:** Manager (ContestNotes, "Question for the HQP manager: a location that changes partway through")

### D49. KH6HAM with KN6VTC, 15m DG 2026-08-22 2341

- **QSO:** `QSO: 21075 DG 2026-08-22 2341 KH6HAM 599 MAU KN6VTC 599 CA`
- **Other side:** `QSO: 21000 DG 2026-08-22 2341 KN6VTC 599 WA KH6HAM 599 MAU` [+0 min]
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - CA --> WA
- **Why:** Version 3.x is correct, the same kind of case as D43. KN6VTC sent a log: LOCATION: WA, and WA sent in all 13 of its QSOs, this one included, so KH6HAM's CA is wrong. KN6VTC's mailing address is in California (Kensington), which is probably where the CA came from: the three stations that logged CA (KH6HAM and WH6EY on FT8, WH6FBP on phone) most likely filled it in from a call lookup, while the three phone stations that copied the exchange (KH6TU, NH6Y, WD6T/KH6) all logged WA. The official run took KH6HAM's side, kept this QSO, and rejected KN6VTC's (D52); this app takes the station's own log. Both runs reject WH6EY's and WH6FBP's CA.
- **Status:** Settled

### D50. KH6TU with KL2A, 20m CW 2026-08-23 0257

- **QSO:** `QSO: 14045 CW 2026-08-23 0257 KH6TU 599 MAU KL2A 599 AK`
- **Other side:** (no log from KL2A)
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - AK --> WA
- **Why:** Version 3.x is correct. KL2A sent no log, and nobody else worked it on 20m CW within ten minutes, so the whole contest votes: WA 4 (AH7RF three times, KH6TU once), AK 2 (this QSO and AD6E's W1AW/KH6 check log at 08-22 2038). The details back WA. KH6TU itself logged KL2A as WA on 15m the day before (08-22 1934). AH7RF logged WA on the same frequency, 14045, 29 minutes before this QSO, so KL2A was most likely on that frequency sending WA. AK is what an Alaska call suggests, so it was most likely filled in from the prefix. The official run accepted it without a check.
- **Status:** Settled

### D51. KH6TU with K9DX, 15m CW 2026-08-23 1948

- **QSO:** `QSO: 21033 CW 2026-08-23 1948 KH6TU 599 MAU K9DX 599 IL`
- **Other side:** (no log from K9DX)
- **Official:** rejected. The entity is incorrect - IL --> DE
- **3.0.13:** accepted.
- **Why:** Neither run had it right. KH6TU logged K9DX as IL at 1948, then a minute later logged `QSO: 21033 CW 2026-08-23 1949 KH6TU 599 MAU K9DX/3 599 DE`. That is a correction: K9DX was signing /3 from Delaware, and the IL was probably filled in from a call history. (WH7T's NE for K9DX at 2016 is most likely DE miscopied; on CW, N and D differ by one dot.) The official run rejected both, this one as IL --> DE and the 1949 QSO as its dupe, so KH6TU lost a QSO it made. 3.0.13 read K9DX/3 as K9DX, kept this first QSO with the wrong location, and rejected the correction as its dupe. Now a contact logged again within three minutes with a different location or form of the call is taken as the correction: the 1949 QSO (DE) is scored and this one is its dupe. KH6TU's score doesn't change. This is the only such pair in the 2026 logs.
- **Status:** Fixed in ef61c23 (3.0.14): the later of the two is scored.

### D52. KN6VTC with KH6HAM, 15m DG 2026-08-22 2341

- **QSO:** `QSO: 21000 DG 2026-08-22 2341 KN6VTC 599 WA KH6HAM 599 MAU`
- **Other side:** `QSO: 21075 DG 2026-08-22 2341 KH6HAM 599 MAU KN6VTC 599 CA` [+0 min]
- **Official:** rejected. The entity is incorrect - WA --> CA
- **3.0.13:** accepted.
- **Why:** The other side of D49. KN6VTC logged what it sent (WA), and three phone stations copied WA from it, so KN6VTC keeps the QSO and KH6HAM, which logged CA, loses it.
- **Status:** Settled

### D53. KY7M with AH6WP, 20m CW 2026-08-23 2339

- **QSO:** `QSO: 14054 CW 2026-08-23 2339 KY7M 599 AZ AH6WP 599 HIL`
- **Other side:** (no log from AH6WP)
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - HIL --> KON
- **Why:** The same case as D48: one of the three HIL QSOs with AH6WP that all come before anyone logged KON.
- **Status:** Manager (see D48)

### D54. KY7M with AH6WP, 20m PH 2026-08-23 0243

- **QSO:** `QSO: 14265 PH 2026-08-23 0243 KY7M 599 AZ AH6WP 599 HIL`
- **Other side:** (no log from AH6WP)
- **Official:** accepted.
- **3.0.13:** rejected. The entity is incorrect - HIL --> KON
- **Why:** The same case as D48: one of the three HIL QSOs with AH6WP that all come before anyone logged KON.
- **Status:** Manager (see D48)

## E. Not in the other station's log (23)

Summary: a station that sent a log is never taken as a unique call; its log is searched, and a QSO not in it is rejected. The official run accepted all of these. The two QSOs must be within 10 minutes (D64, D67 and D68 are 15, 11 and 15 minutes apart; D56, D65 and D66 a whole number of hours apart wait for the manager). A log with no QSO at all in the QSO's mode doesn't cover that mode, so those QSOs count (D59 to D62, D70 to D74, D77, fixed in 3.0.14).

### D55. AA6MU with KH6TU, 15m CW 2026-08-22 2322

- **QSO:** `QSO: 21040 CW 2026-08-22 2322 AA6MU 599 CA KH6TU 599 MAU`
- **Other side:** `QSO: 21321 PH 2026-08-22 2252 KH6TU 599 MAU AA6MU 599 CA` [-30 min]
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** Version 3.x is correct by the rules: the QSO isn't in KH6TU's log. AA6MU's clock is good (its other four QSOs with KH6TU match KH6TU's times to the minute), and its log is in order around 2322 (W1AW/KH6 at 2319, WH7T at 2320). KH6TU's last QSO before a two-hour gap is W7GF at 2308 on 21040 CW, the same frequency AA6MU logged, and its next is at 0128 on 20m. So KH6TU may well have still been on 21040 and made a QSO it didn't log, or AA6MU logged a QSO that KH6TU never completed. Either way, KH6TU's log doesn't have it, and nobody else logged KH6TU between 2308 and 0128. The nearest QSO between them is the 15m phone QSO at 2252, which both logged and which is already matched. The official run seems to have paired this CW QSO with that phone QSO, 30 minutes apart.
- **Status:** Settled

### D56. AH7RF with WA6OUD, 20m CW 2026-08-23 0024

- **QSO:** `QSO: 14044 CW 2026-08-23 0024 AH7RF 599 KOH WA6OUD 599 CA`
- **Other side:** (WA6OUD log: no QSO with AH7RF on 20m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** Version 3.x is correct by the rules: WA6OUD's log has no QSO with AH7RF within ten minutes. But it is most likely one QSO with a wrong hour. WA6OUD's only QSO with AH7RF is `QSO: 14000 CW 2026-08-23 0323 WA6OUD 599 CA AH7RF 599 KOH`, the same minute give or take one, three hours later, and AH7RF has no QSO with WA6OUD then. WA6OUD's log looks typed in by hand (six QSOs, every frequency a band edge), so an hour typed as 03 for 00 is easy. The household fits too: K6ICS, who shares WA6OUD's address in Downey and operates W6JPL, worked AH7RF at 0019 on the same frequency, five minutes before this QSO. Both runs reject WA6OUD's 0323 side; the official run accepted AH7RF's side without finding it in WA6OUD's log. Whether a whole-hour difference with matching minutes can be forgiven is the third manager question (KH6TU and VE7CV, 61 minutes apart); this case has been added to it.
- **Status:** Manager (ContestNotes, "Question for the HQP manager: a clock an hour off")

### D57. AH7RF with VE3CWU, 15m CW 2026-08-24 0147

- **QSO:** `QSO: 21041 CW 2026-08-24 0147 AH7RF 599 KOH VE3CWU 599 ON`
- **Other side:** (VE3CWU log: no QSO with AH7RF on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** Version 3.x is correct: the QSO isn't in VE3CWU's log. VE3CWU's log has a gap from 0106 (KH6KB on 20m) to 0231 (AH6WP on 20m) and no 15m QSO that evening at all. Its one QSO with AH7RF is on 20m at 0258, which AH7RF also logged and which counts in both runs. AH7RF most likely logged another station, or a QSO that wasn't completed, as VE3CWU at 0147, in the middle of a 15m run (W4CMG 0144, AE7PV 0148). Nobody else logged VE3CWU near that time. The official run accepted it without finding it in VE3CWU's log.
- **Status:** Settled

### D58. K5QQ with WH6EY, 15m DG 2026-08-22 1917

- **QSO:** `QSO: 21074 DG 2026-08-22 1917 K5QQ 599 MO WH6EY 599 KAU`
- **Other side:** (WH6EY log: no QSO with K5QQ on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. This QSO is not in the other operators log or the call may be busted: 
- **Why:** Version 3.x is correct: the QSO isn't in WH6EY's log. WH6EY was on 21074 FT8 then, but its log goes from VY1/DL1YAF at 1909 to KF0UR at 1920 with nothing in between. On FT8 that usually means a QSO that K5QQ logged and WH6EY never finished (a missed RR73). K5QQ's log has every QSO twice, so this QSO is in it twice. The official run kept the first copy and rejected the second as a dupe, without finding it in WH6EY's log. Version 3.x checks the kept copy against WH6EY's log, rejects it as not in log, and then rejects the second copy for the same reason. K5QQ's other QSO with WH6EY (40m at 1053 on 08-23) is in both logs and counts.
- **Status:** Settled

### D59. KH6HAM with K5CM, 15m DG 2026-08-22 1732

- **QSO:** `QSO: 21075 DG 2026-08-22 1732 KH6HAM 599 MAU K5CM 599 OK`
- **Other side:** (K5CM log: no QSO with KH6HAM on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** The official run is right, pending the manager. K5CM's log has 11 CW and 2 phone QSOs at all, so it doesn't cover FT8; WH6EY logged K5CM on 15m FT8 too, at 1743 (D72), so the station was on FT8 and left those QSOs out of its log. 3.0.13 rejected this as not in log; now a log with no QSO in a mode is treated as not covering that mode, and the QSO is judged as if K5CM sent no log, so it counts. Put to the manager as question 5.
- **Status:** Fixed in eb3ef53 (3.0.14), and Manager (ContestNotes, "Question for the HQP manager: a log with no QSOs in a mode")

### D60. KH6HAM with WD0BRP, 15m DG 2026-08-22 1734

- **QSO:** `QSO: 21075 DG 2026-08-22 1734 KH6HAM 599 MAU WD0BRP 599 KS`
- **Other side:** (WD0BRP log: no QSO with KH6HAM on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** The official run is right, pending the manager. WD0BRP's log has no digital QSO at all, so it doesn't cover FT8; WH6EY logged WD0BRP on 15m FT8 too, at 1737 (D71), so the station was on FT8 and left those QSOs out of its log. 3.0.13 rejected this as not in log; now a log with no QSO in a mode is treated as not covering that mode, and the QSO is judged as if WD0BRP sent no log, so it counts. Put to the manager as question 5.
- **Status:** Fixed in eb3ef53 (3.0.14), and Manager (ContestNotes, "Question for the HQP manager: a log with no QSOs in a mode")

### D61. KH6HAM with N5KW, 15m DG 2026-08-22 1738

- **QSO:** `QSO: 21075 DG 2026-08-22 1738 KH6HAM 599 MAU N5KW 599 OK`
- **Other side:** (N5KW log: no QSO with KH6HAM on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** The official run is right, pending the manager. N5KW's log has no digital QSO at all, so it doesn't cover FT8; WH6EY logged N5KW on 15m FT8 too, at 1745 (D73), so the station was on FT8 and left those QSOs out of its log. 3.0.13 rejected this as not in log; now a log with no QSO in a mode is treated as not covering that mode, and the QSO is judged as if N5KW sent no log, so it counts. Put to the manager as question 5.
- **Status:** Fixed in eb3ef53 (3.0.14), and Manager (ContestNotes, "Question for the HQP manager: a log with no QSOs in a mode")

### D62. KH6HAM with VE3RQ, 15m DG 2026-08-22 1752

- **QSO:** `QSO: 21075 DG 2026-08-22 1752 KH6HAM 599 MAU VE3RQ 599 ON`
- **Other side:** (VE3RQ log: no QSO with KH6HAM on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** The official run is right, pending the manager. VE3RQ's log has no digital QSO at all, so it doesn't cover FT8; WH6EY logged VE3RQ on 15m FT8 too, at 1754 (D74), so the station was on FT8 and left those QSOs out of its log. 3.0.13 rejected this as not in log; now a log with no QSO in a mode is treated as not covering that mode, and the QSO is judged as if VE3RQ sent no log, so it counts. Put to the manager as question 5.
- **Status:** Fixed in eb3ef53 (3.0.14), and Manager (ContestNotes, "Question for the HQP manager: a log with no QSOs in a mode")

### D63. KH6HAM with JA6GCE, 15m DG 2026-08-23 0256

- **QSO:** `QSO: 21075 DG 2026-08-23 0256 KH6HAM 599 MAU JA6GCE 599 DX`
- **Other side:** (JA6GCE log: no QSO with KH6HAM on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** Version 3.x is correct: the QSO isn't in JA6GCE's log. JA6GCE's log does have digital QSOs (NH6D, KH6ML and WH6EY on FT8), so it covers the mode and the D59 rule doesn't apply. It has nothing between KH6ML at 0143 (FT8) and WH7T at 0556 (CW), and no QSO with KH6HAM at all. On FT8 that usually means a QSO that KH6HAM logged and JA6GCE never finished. The official run accepted it without finding it in JA6GCE's log.
- **Status:** Settled

### D64. KH6ML with JF1TEU, 20m PH 2026-08-23 0618

- **QSO:** `QSO: 14270 PH 2026-08-23 0618 KH6ML 599 WHN JF1TEU 599 DX`
- **Other side:** `QSO: 14000 PH 2026-08-23 0633 JF1TEU 599 DX KH6ML 599 WHM` [+15 min]
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** Version 3.x is correct by the rules. It is the same QSO: JF1TEU's whole log is `QSO: 14000 PH 2026-08-23 0633 JF1TEU 599 DX KH6ML 599 WHM`, typed in by hand (the frequency is a band edge, and WHM is a typo for WHN). KH6ML logged JF1TEU at 0618 in a run on 14270, and KH6ML's clock is good (K6GHA logged its KH6ML QSO at 0622, the same minute as KH6ML). But the two logs are 15 minutes apart, and the logs must agree within 10 minutes (kept on 2026-12-09, and kept again for this entry on 2026-12-15). Both runs reject JF1TEU's side for WHM; the official run accepted KH6ML's.
- **Status:** Settled

### D65. KH6TU with VE7CV, 15m CW 2026-08-23 1958

- **QSO:** `QSO: 21033 CW 2026-08-23 1958 KH6TU 599 MAU VE7CV 599 BC`
- **Other side:** `QSO: 21033 CW 2026-08-23 1857 VE7CV 599 BC KH6TU 599 MAU` [-61 min]
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** Version 3.x is correct by the rules: the two logs are 61 minutes apart. But it is the same QSO: same band, frequency, mode, calls and exchanges, and neither log has another QSO with the other station. It looks like one clock was an hour off. This is the case the third manager question was written for. D66 is the other side, and D56 was added to the question as a second case.
- **Status:** Manager (ContestNotes, "Question for the HQP manager: a clock an hour off")

### D66. VE7CV with KH6TU, 15m CW 2026-08-23 1857

- **QSO:** `QSO: 21033 CW 2026-08-23 1857 VE7CV 599 BC KH6TU 599 MAU`
- **Other side:** `QSO: 21033 CW 2026-08-23 1958 KH6TU 599 MAU VE7CV 599 BC` [+61 min]
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** The other side of D65: the same QSO, 61 minutes apart.
- **Status:** Manager (see D65)

### D67. WD6T/KH6 with W6JPL, 20m PH 2026-08-24 0354

- **QSO:** `QSO: 14200 PH 2026-08-24 0354 WD6T/KH6 599 MAU W6JPL 599 CA`
- **Other side:** `QSO: 14000 PH 2026-08-24 0343 W6JPL 599 CA WD6T/KH6 599 MAU` [-11 min]
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** Version 3.x is correct by the rules: the two logs are 11 minutes apart, one more than the 10 allowed (kept for D64). It is almost certainly the same QSO. WD6T/KH6 logged W6JPL at 0354 in a fast run on 14200, and its clock is good (K6ICS's QSOs at 0043 and 0053 match WD6T/KH6's 0042 and 0052). W6JPL's and WA6OUD's logs, from one household in Downey, look typed in by hand (every frequency a band edge), and both put WD6T/KH6 at 0343. WD6T/KH6 has no WA6OUD QSO then, and both runs reject WA6OUD's 0343. The official run accepted WD6T/KH6's side.
- **Status:** Settled

### D68. WD6T/KH6 with WA6OUD, 15m PH 2026-08-23 2103

- **QSO:** `QSO: 21200 PH 2026-08-23 2103 WD6T/KH6 599 MAU WA6OUD 599 CA`
- **Other side:** `QSO: 21000 PH 2026-08-23 2118 WA6OUD 599 CA WD6T/KH6 599 MAU` [+15 min]
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** Version 3.x is correct by the rules: the two logs are 15 minutes apart. WD6T/KH6 logged WA6OUD and W6JPL together at 2103 in its run on 21200. W6JPL logged its QSO at 2105, which matches and counts, but WA6OUD logged 2118, most likely because the time was typed in later (WA6OUD's log is hand-entered; see D56 and D67). Same rule as D64 and D67. The official run accepted WD6T/KH6's side and rejected WA6OUD's.
- **Status:** Settled

### D69. WD6T/KH6 with KA6BIM, 15m PH 2026-08-23 0016

- **QSO:** `QSO: 21300 PH 2026-08-23 0016 WD6T/KH6 599 MAU KA6BIM 599 OR`
- **Other side:** (KA6BIM log: no QSO with WD6T/KH6 on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** Version 3.x is correct: the QSO isn't in KA6BIM's log. KA6BIM's log (N1MM, 19 QSOs) has no QSO with WD6T/KH6 at all, and nothing between W1AW/KH6 at 2218 and W1AW/KH6 at 0414. WD6T/KH6 logged KA6BIM at 0016 in a fast phone run on 21300, three QSOs a minute. In a run that fast, a busted call or a QSO that wasn't completed is likely. KA6BIM's other QSOs with Hawai'i stations all match. The official run accepted it without finding it in KA6BIM's log.
- **Status:** Settled

### D70. WH6EY with F4BHK, 20m DG 2026-08-23 0515

- **QSO:** `QSO: 14074 DG 2026-08-23 0515 WH6EY 599 KAU F4BHK 599 DX`
- **Other side:** (F4BHK log: no QSO with WH6EY on 20m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** The official run is right, pending the manager. F4BHK's log has no digital QSO at all, so it doesn't cover FT8. 3.0.13 rejected this as not in log; now a log with no QSO in a mode is treated as not covering that mode, and the QSO is judged as if F4BHK sent no log, so it counts. Put to the manager as question 5.
- **Status:** Fixed in eb3ef53 (3.0.14), and Manager (ContestNotes, "Question for the HQP manager: a log with no QSOs in a mode")

### D71. WH6EY with WD0BRP, 15m DG 2026-08-22 1737

- **QSO:** `QSO: 21074 DG 2026-08-22 1737 WH6EY 599 KAU WD0BRP 599 KS`
- **Other side:** (WD0BRP log: no QSO with WH6EY on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** The official run is right, pending the manager. WD0BRP's log has no digital QSO at all, so it doesn't cover FT8; KH6HAM logged WD0BRP on 15m FT8 too, at 1734 (D60), so the station was on FT8 and left those QSOs out of its log. 3.0.13 rejected this as not in log; now a log with no QSO in a mode is treated as not covering that mode, and the QSO is judged as if WD0BRP sent no log, so it counts. Put to the manager as question 5.
- **Status:** Fixed in eb3ef53 (3.0.14), and Manager (ContestNotes, "Question for the HQP manager: a log with no QSOs in a mode")

### D72. WH6EY with K5CM, 15m DG 2026-08-22 1743

- **QSO:** `QSO: 21074 DG 2026-08-22 1743 WH6EY 599 KAU K5CM 599 OK`
- **Other side:** (K5CM log: no QSO with WH6EY on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** The official run is right, pending the manager. K5CM's log has 11 CW and 2 phone QSOs at all, so it doesn't cover FT8; KH6HAM logged K5CM on 15m FT8 too, at 1732 (D59), so the station was on FT8 and left those QSOs out of its log. 3.0.13 rejected this as not in log; now a log with no QSO in a mode is treated as not covering that mode, and the QSO is judged as if K5CM sent no log, so it counts. Put to the manager as question 5.
- **Status:** Fixed in eb3ef53 (3.0.14), and Manager (ContestNotes, "Question for the HQP manager: a log with no QSOs in a mode")

### D73. WH6EY with N5KW, 15m DG 2026-08-22 1745

- **QSO:** `QSO: 21074 DG 2026-08-22 1745 WH6EY 599 KAU N5KW 599 OK`
- **Other side:** (N5KW log: no QSO with WH6EY on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** The official run is right, pending the manager. N5KW's log has no digital QSO at all, so it doesn't cover FT8; KH6HAM logged N5KW on 15m FT8 too, at 1738 (D61), so the station was on FT8 and left those QSOs out of its log. 3.0.13 rejected this as not in log; now a log with no QSO in a mode is treated as not covering that mode, and the QSO is judged as if N5KW sent no log, so it counts. Put to the manager as question 5.
- **Status:** Fixed in eb3ef53 (3.0.14), and Manager (ContestNotes, "Question for the HQP manager: a log with no QSOs in a mode")

### D74. WH6EY with VE3RQ, 15m DG 2026-08-22 1754

- **QSO:** `QSO: 21074 DG 2026-08-22 1754 WH6EY 599 KAU VE3RQ 599 ON`
- **Other side:** (VE3RQ log: no QSO with WH6EY on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** The official run is right, pending the manager. VE3RQ's log has no digital QSO at all, so it doesn't cover FT8; KH6HAM logged VE3RQ on 15m FT8 too, at 1752 (D62), so the station was on FT8 and left those QSOs out of its log. 3.0.13 rejected this as not in log; now a log with no QSO in a mode is treated as not covering that mode, and the QSO is judged as if VE3RQ sent no log, so it counts. Put to the manager as question 5.
- **Status:** Fixed in eb3ef53 (3.0.14), and Manager (ContestNotes, "Question for the HQP manager: a log with no QSOs in a mode")

### D75. WH6EY with KE8FT, 15m DG 2026-08-22 2120

- **QSO:** `QSO: 21074 DG 2026-08-22 2120 WH6EY 599 KAU KE8FT 599 CA`
- **Other side:** (KE8FT log: no QSO with WH6EY on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** Version 3.x is correct: the QSO isn't in KE8FT's log. KE8FT's log (23 QSOs, FT8 and phone) has nothing between NH6D at 2033 and KH6TU at 2252. Each station has one 15m FT8 QSO with the other that the other didn't log: WH6EY at 08-22 2120 (this one) and KE8FT at 08-23 1718. They are 20 hours apart, and WH6EY's log around 1718 (W0RH 1716, N5WJS 1719) has no KE8FT, so they aren't one QSO with a wrong date. Most likely each was a QSO only one side finished. Both runs reject KE8FT's 1718, and the official run accepted this one without finding it in KE8FT's log. The other two QSOs between them (20m at 0813 and 40m at 1550 on 08-23) are in both logs and count.
- **Status:** Settled

### D76. WH6EY with JA6GCE, 15m DG 2026-08-22 2124

- **QSO:** `QSO: 21074 DG 2026-08-22 2124 WH6EY 599 KAU JA6GCE 599 DX`
- **Other side:** (JA6GCE log: no QSO with WH6EY on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** Version 3.x is correct, the same as D63: JA6GCE's log covers FT8 but has no QSO at 2124. It goes from AH7RF at 2115 (CW) to WH6R at 2154 (CW). JA6GCE's other two QSOs with WH6EY (20m at 0710 and 40m at 0926 on 08-23) are in both logs and count. The official run accepted this one without finding it in JA6GCE's log.
- **Status:** Settled

### D77. WH6EY with K0TC, 15m DG 2026-08-23 1956

- **QSO:** `QSO: 21074 DG 2026-08-23 1956 WH6EY 599 KAU K0TC 599 MN`
- **Other side:** (K0TC log: no QSO with WH6EY on 15m within 2 hours)
- **Official:** accepted.
- **3.0.13:** rejected. Not in log: the other station sent a log and this QSO is not in it
- **Why:** The official run is right, pending the manager. K0TC's log has no digital QSO at all, so it doesn't cover FT8. 3.0.13 rejected this as not in log; now a log with no QSO in a mode is treated as not covering that mode, and the QSO is judged as if K0TC sent no log, so it counts. Put to the manager as question 5.
- **Status:** Fixed in eb3ef53 (3.0.14), and Manager (ContestNotes, "Question for the HQP manager: a log with no QSOs in a mode")

## F. Mode and contest period (3)

Summary: D78 is at 0400, after the contest ended at 0359. D79 and D80 were logged as CW on a phone frequency, while the other station logged phone at the same minute.

### D78. AH7RF with KZ2V, 40m CW 2026-08-24 0400

- **QSO:** `QSO: 7042 CW 2026-08-24 0400 AH7RF 599 KOH KZ2V 599 CA`
- **Other side:** (no log from KZ2V)
- **Official:** accepted.
- **3.0.13:** rejected. The QSO is outside the contest period
- **Why:** Version 3.x is correct: rule 1 ends the contest at 0359 UTC (6 pm Sunday in Hawai'i), and this QSO is logged at 0400. AH7RF's clock is good: of the QSOs other logs share with AH7RF, 168 have the same minute, 27 are a minute earlier in AH7RF's log and 8 a minute later, and its last QSOs match (AD7N 0351, KY7M 0356). So the QSO was made after the end. It is the only 2026 QSO outside the contest period. KZ2V sent no log; its two other QSOs with AH7RF count in both runs. The official run accepted it.
- **Status:** Settled

### D79. N6GEO with WD6T/KH6, 15m CW 2026-08-22 2358

- **QSO:** `QSO: 21270 CW 2026-08-22 2358 N6GEO 599 CA WD6T/KH6 599 MAU`
- **Other side:** `QSO: 21300 PH 2026-08-22 2358 WD6T/KH6 599 MAU N6GEO 599 CA` [+0 min]
- **Official:** accepted.
- **3.0.13:** rejected. The mode does not match - CW --> PH
- **Why:** Version 3.x is correct by the rules: the mode is part of the QSO, and N6GEO logged it wrong. N6GEO's log (N1MM) has every QSO as CW, but three are on phone frequencies, in the middle of phone runs: 21307 at 2339 (the W1AW/KH6 LHN run), 21322 at 2340 (NH6Y, D80) and 21270 at 2358 (WD6T/KH6, this one). WD6T/KH6 and NH6Y logged their QSOs as phone at the same minute. So N6GEO most likely worked these stations on phone with the logger still set to CW. The QSO happened, but N6GEO logged the wrong mode, and a wrong mode is treated like a wrong call or location: N6GEO loses the QSO, and the station that logged it correctly (WD6T/KH6) keeps it. The official run accepted N6GEO's side. N6GEO's 2339 QSO, logged as CW in the LHN phone run, is rejected by both runs.
- **Status:** Settled

### D80. N6GEO with NH6Y, 15m CW 2026-08-22 2340

- **QSO:** `QSO: 21322 CW 2026-08-22 2340 N6GEO 599 CA NH6Y 599 MAU`
- **Other side:** `QSO: 21322 PH 2026-08-22 2340 NH6Y 599 MAU N6GEO 599 CA` [+0 min]
- **Official:** accepted.
- **3.0.13:** rejected. The mode does not match - CW --> PH
- **Why:** The same as D79: N6GEO logged a phone QSO on 21322, in NH6Y's phone run, as CW. NH6Y logged it as phone at the same minute and keeps it; N6GEO loses it for the wrong mode. The official run accepted N6GEO's side.
- **Status:** Settled

## Score differences (noted only)

The table compares the official scores with 3.0.13, the run this review
started from. The fixes in 3.0.14 change eight scores: JH7UJU 350 to 418,
K6FA 539 to 572, W5RAW 2 to 8, AH6K 2304 to 2470, WH6FBP 460 to 528,
KH6HAM 33801 to 34485, WH6EY 150624 to 152640 and IX1CKN 5 to 2.

| Log | Location | Official | 3.0.13 | Change |
|---|---|---:|---:|---:|
| AA1AO | OR | 156 | 138 | -18 |
| AA6MU | CA | 2163 | 2142 | -21 |
| AA7V | AZ | 1428 | 1411 | -17 |
| AC7RX | WA | 240 | 216 | -24 |
| AH6HY | PRL | 7905 | 7740 | -165 |
| AH6K | KAU | 2600 | 2304 | -296 |
| AH7RF | KOH | 72924 | 72216 | -708 |
| AJ4LN | VA | 161 | 175 | +14 |
| JE1LFX | DX | 1536 | 1488 | -48 |
| JH7UJU | DX | 418 | 350 | -68 |
| K1GQ | NH | 935 | 884 | -51 |
| K2AL | NJ | 350 | 370 | +20 |
| K2YG | NJ | 144 | 156 | +12 |
| K5QQ | MO | 84 | 72 | -12 |
| K6FA | CA | 572 | 539 | -33 |
| K6GHA | CA | 5292 | 5320 | +28 |
| K6ICS | CA | 945 | 885 | -60 |
| KE8FT | CA | 500 | 470 | -30 |
| KH6HAM | MAU | 35438 | 33801 | -1637 |
| KH6KB | HIL | 23598 | 23085 | -513 |
| KH6ML | WHN | 17499 | 17080 | -419 |
| KH6TU | MAU | 122754 | 121014 | -1740 |
| KJ6MBW | CA | 1173 | 1207 | +34 |
| KN6BAZ | KOH | 18 | 12 | -6 |
| KN6VTC | WA | 182 | 203 | +21 |
| KY7M | AZ | 992 | 944 | -48 |
| N6GEO | CA | 360 | 300 | -60 |
| N6MU | CA | 870 | 900 | +30 |
| N6RO | CA | 2640 | 2688 | +48 |
| N6TQ | CA | 2047 | 2093 | +46 |
| N7EPD | WA | 1900 | 1940 | +40 |
| NO5Z | NM | 161 | 120 | -41 |
| NV4T | SC | 64 | 72 | +8 |
| VE7CV | BC | 196 | 175 | -21 |
| W0PI | MN | 102 | 114 | +12 |
| W3KZX | MD | 6 | 4 | -2 |
| W5RAW | TX | 8 | 2 | -6 |
| W6JPL | CA | 52 | 33 | -19 |
| W9QL | IL | 22 | 26 | +4 |
| WA2JQK | NY | 45 | 60 | +15 |
| WA4LDU | SC | 60 | 68 | +8 |
| WA5LFD | TX | 650 | 676 | +26 |
| WA6OUD | CA | 24 | 12 | -12 |
| WD6T | MAU | 45756 | 45384 | -372 |
| WH6EY | KAU | 154812 | 150624 | -4188 |
| WH6FBP | KAU | 576 | 460 | -116 |
| WH6R | HON | 11865 | 11526 | -339 |
| WH7T | HIL | 28272 | 27776 | -496 |
