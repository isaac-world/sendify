# Product rules

This page holds the product behaviour from `AGENTS.md`: the overview, the two roles, and the functional requirements (§§1, 2, and 4). The short form is in [`AGENTS.md`](../../AGENTS.md). Matching is also drawn in [matching flow](../architecture/matching-flow.md). Contact is also drawn in [contact journey](../architecture/user-journey-contact.md).

## 1. Project Overview

**Sendify** is a peer-to-peer parcel-delivery matchmaking platform. It connects **Senders** (people who need to ship a parcel) with **Travelers** (people already making a trip who have spare carrying capacity). The platform does **not** handle payments or logistics — it only facilitates the match and hands off communication to existing channels. The app is free for users at launch. Any later monetisation model (ads, premium features, a transaction fee, or another option) will be decided later; Open Question #4 stays open.

### Core value proposition

- Zero courier fees for senders (negotiated directly with travelers)
- Extra income / goodwill for travelers
- Community-driven, low-cost, volunteer-friendly infrastructure

---

## 2. Roles & Dual-Mode Users

A single registered account can act as **both** a Sender and a Traveler simultaneously. The UI must make role-switching effortless and always make it obvious which mode the user is currently operating in.

|Role|Primary action|Dashboard shows|
|---|---|---|
|**Traveler**|Post a trip (route, date, capacity, price)|Matching sender requests|
|**Sender**|Post a send request (route, deadline, parcel details)|Matching traveler trips|

---


## 4. Functional Requirements

### 4.1 Registration & Auth

- Mobile number is the primary identity (OTP-based verification)
- The same OTP send and verify endpoints serve a new number and an existing number. Send does not reveal which one it is. Verify creates the user when the number is new, and signs in the existing user otherwise. Both receive new access and refresh tokens
- No password required at MVP; add social login later
- JWT-based session tokens; refresh token rotation

### 4.2 Trip Posting (Traveler)

Required fields:

- Departure location (city/country)
- Destination location (city/country)
- Travel date (single date at MVP)
- Accepted parcel types (multi-select from `ParcelType`)
- Max weight the traveler can carry (kg)
- Asking price (currency + amount, or "negotiable")
- Contact channels the traveler is reachable on

Optional:

- Notes / restrictions

### 4.3 Send Request Posting (Sender)

Required fields:

- From location
- To location
- Latest delivery deadline (date)
- Parcel type
- Parcel weight (kg)

Optional:

- Parcel dimensions
- Notes

### 4.4 Matching Logic

A Trip matches a SendRequest when **all** of the following are true:

1. Trip departure city == SendRequest from city (case-insensitive, normalised)
2. Trip destination city == SendRequest to city
3. Trip travel date <= SendRequest deadline
4. Trip accepted parcel types includes SendRequest parcel type
5. Trip max weight >= SendRequest weight
6. `TripStatus == Active`
7. `SendRequestStatus == Open`

Matching is **bidirectional**: both dashboards query the same logic.

### 4.5 Contact Flow

1. Sender clicks **Contact** on a matching trip card
2. System displays the traveler's available `ContactChannel` list
3. Each channel deeplinks to the appropriate native app or protocol (e.g. `https://wa.me/...`, `tel:...`, `mailto:...`, `https://t.me/...`)
4. System logs a `ContactEvent` (sender id, traveler id, trip id, send-request id, channel chosen, timestamp) — no PII beyond what's already stored

### 4.6 Trip Deactivation (Traveler)

- Traveler can toggle `TripStatus` between `Active` and `Occupied` with a single tap
- When `Occupied`, the trip is hidden from all sender dashboards
- An `Occupied` trip can return to `Active`
- A traveler can set the status to `Cancelled`. `Cancelled` does not transition back to `Active` or `Occupied`
- The expiry instant is stored on the trip as `expires_at`: 24 hours after the travel date ends in `Asia/Baku` (UTC+4, no daylight saving). The clock does not change the stored status. Match listings and contact reject a trip past `expires_at`

---
