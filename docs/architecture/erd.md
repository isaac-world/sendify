# Entity relationship diagram

This is the target model. Phase 0 does not create tables or migrations. Phase 1 adds the schema.

`USER.phoneNumber` is the encrypted E.164 value. A one-way hash is not enough, because OTP delivery and contact deeplinks need the real number. The UI shows only the last 4 digits.

City columns use the PostgreSQL collation `az-Latn-AZ-x-icu`. Names are trimmed, internal whitespace is collapsed, and title case is applied with the `az-AZ` culture before they are stored. `fromCitySearchKey` and `toCitySearchKey` are the NFD form with diacritics removed. They exist for a later fuzzy fallback. The match itself compares canonical names.

Dates that are an instant (`createdAt`, `occurredAt`) are stored in UTC (`timestamptz`). A travel date and a deadline are calendar dates. Money is `decimal(18,2)` plus an ISO 4217 code. The API does not format currency and does not convert it.

```mermaid
erDiagram
    USER {
        uuid id PK
        string phoneNumber "Encrypted E.164 value"
        string displayName
        string locale "BCP 47 locale"
        string timeZone "Default Asia/Baku"
        datetime createdAt
    }
    TRIP {
        uuid id PK
        uuid travelerId FK
        string fromCity "Normalised departure city"
        string toCity "Normalised destination city"
        string fromCitySearchKey
        string toCitySearchKey
        date travelDate
        string acceptedParcelTypes "Set of ParcelType values"
        decimal maxWeightKg
        decimal price "Empty when the price is negotiable"
        string currency "ISO 4217 code"
        boolean priceNegotiable
        string contactChannels "Set of ContactChannel values"
        string notes
        string status "Active or Occupied"
        datetime createdAt
    }
    SEND_REQUEST {
        uuid id PK
        uuid senderId FK
        string fromCity "Normalised origin city"
        string toCity "Normalised destination city"
        string fromCitySearchKey
        string toCitySearchKey
        date deadline
        string parcelType
        decimal weightKg
        decimal lengthCm "Optional"
        decimal widthCm "Optional"
        decimal heightCm "Optional"
        string notes
        string status "Open"
        datetime createdAt
    }
    CONTACT_EVENT {
        uuid id PK
        uuid senderId FK
        uuid travelerId FK
        uuid tripId FK
        uuid sendRequestId FK
        string channel
        datetime occurredAt
    }
    CITY_ALIAS {
        uuid id PK
        string canonical
        string alias UK
    }

    USER ||--o{ TRIP : "posts as traveler"
    USER ||--o{ SEND_REQUEST : "posts as sender"
    USER ||--o{ CONTACT_EVENT : "initiates as sender"
    USER ||--o{ CONTACT_EVENT : "is contacted as traveler"
    TRIP ||--o{ CONTACT_EVENT : "is contacted about"
    SEND_REQUEST ||--o{ CONTACT_EVENT : "is contacted about"
```

`CITY_ALIAS` is not a foreign key from `TRIP` or `SEND_REQUEST`. Matching resolves both city strings through this table and then compares the canonical names. `alias` is unique. The first rows are:

| Canonical | Alias |
| --- | --- |
| Bakı | Baku |
| Bakı | Баку |
| Gəncə | Ganja |
| Gəncə | Gence |
| Sumqayıt | Sumgait |
| Lənkəran | Lankaran |
| Naxçıvan | Nakhchivan |

Parcel types are Documents, Electronics, Clothing, Food, and Fragile. Contact channels are SMS, Call, WhatsApp, Telegram, and Email.

`TRIP.status` is `Active` or `Occupied`. A trip also stops matching 24 hours after `travelDate`, because it is no longer `Active`. `SEND_REQUEST.status` for a request that can match is `Open`.

Identifiers are UUIDs. They are not sequential integers.
