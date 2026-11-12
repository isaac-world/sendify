# Matching algorithm

A trip matches a send request only when every condition below is true. The sender dashboard and the traveler dashboard use this same decision. There is no second set of rules.

Before the city comparisons, both sides are normalised and resolved:

1. Trim leading and trailing whitespace.
2. Collapse internal whitespace to a single space.
3. Apply title case with the `az-AZ` culture, so `bakı` becomes `Bakı`.
4. Replace an alias with its canonical city from `CITY_ALIAS`.

The comparison then uses the resolved names. A name that is not an alias stays as its normalised text. The diacritic-stripped search key is not one of the seven conditions.

`Occupied` and `Cancelled` fail condition 6. A trip past `expires_at` can still be `Active`. `expires_at` is 24 hours after the travel date ends in `Asia/Baku`, stored in UTC. The clock does not change the stored status. Match listings and contact reject that trip in addition to the seven conditions.

```mermaid
flowchart TD
    startNode([Start]) --> normalise["Normalise both city pairs and resolve CityAlias"]
    normalise --> fromCity{"1. Departure city equals from city?"}
    fromCity -->|No| noMatch([No match])
    fromCity -->|Yes| toCity{"2. Destination city equals to city?"}
    toCity -->|No| noMatch
    toCity -->|Yes| onDate{"3. Travel date is on or before the deadline?"}
    onDate -->|No| noMatch
    onDate -->|Yes| parcel{"4. Accepted parcel types include the parcel type?"}
    parcel -->|No| noMatch
    parcel -->|Yes| weight{"5. Max weight is at least the parcel weight?"}
    weight -->|No| noMatch
    weight -->|Yes| active{"6. TripStatus is Active?"}
    active -->|No| noMatch
    active -->|Yes| open{"7. SendRequestStatus is Open?"}
    open -->|No| noMatch
    open -->|Yes| matched([Match])
```

| # | Condition |
| --- | --- |
| 1 | Trip departure city equals the send request `from` city, after normalisation and alias resolution |
| 2 | Trip destination city equals the send request `to` city, the same way |
| 3 | Trip travel date is on or before the send request deadline |
| 4 | The trip's accepted parcel types include the send request parcel type |
| 5 | Trip max weight is greater than or equal to the send request weight |
| 6 | `TripStatus` is `Active` |
| 7 | `SendRequestStatus` is `Open` |

An implementation may test the cheap status checks first. A pair is still a match only when all seven succeed.
