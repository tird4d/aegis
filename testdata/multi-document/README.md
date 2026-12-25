# Test claim with several documents (spec 10, T10.1)

All names, companies and numbers are fictional. Send all 6 files as **one** claim: policy `POL-1001`, peril Water, incident date 16.12.2026.

| File | What it is | Expected result |
|---|---|---|
| `rechnung-klempner.pdf` | Invoice 18.12.2026, 1.284,50 € | Counted; warning `PossibleDuplicateInvoice` |
| `rechnung-trocknung.pdf` | Invoice 22.12.2026, 2.346,00 € | Counted, no warning |
| `IMG_2041.jpg` | Photo of the first invoice | Counted; warning `PossibleDuplicateInvoice` |
| `kostenvoranschlag-maler.pdf` | Estimate, 1.963,50 € | Not counted |
| `foto-decke.jpg` | Picture of a water stain, no text | Photo, never sent to a model |
| `scan_003.pdf` | Broken on purpose (PDF header, then noise) | Unreadable; still listed in the panel |

Payout of the tool: 4.915,00 € − 500,00 € = 4.415,00 €. After the handler leaves the duplicate out: **3.130,50 €**. Expected recommendation: `ReferToExpert`.
