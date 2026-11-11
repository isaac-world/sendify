Feature: Matching trips to send requests

  Scenario: All seven conditions produce a match
    Given an active trip from "Tbilisi" to "Istanbul" on "2026-12-15" accepting "Documents" up to 5 kg
    And an open send request from "Tbilisi" to "Istanbul" by "2026-12-20" for "Documents" weighing 2 kg
    When the matching engine runs
    Then the trip matches the send request

  Scenario: Different departure city produces no match
    Given an active trip from "Tbilisi" to "Istanbul" on "2026-12-15" accepting "Documents" up to 5 kg
    And an open send request from "Baku" to "Istanbul" by "2026-12-20" for "Documents" weighing 2 kg
    When the matching engine runs
    Then the trip does not match the send request

  Scenario: Travel date after the deadline produces no match
    Given an active trip from "Tbilisi" to "Istanbul" on "2026-12-21" accepting "Documents" up to 5 kg
    And an open send request from "Tbilisi" to "Istanbul" by "2026-12-20" for "Documents" weighing 2 kg
    When the matching engine runs
    Then the trip does not match the send request

  Scenario: Parcel type the trip does not accept produces no match
    Given an active trip from "Tbilisi" to "Istanbul" on "2026-12-15" accepting "Documents" up to 5 kg
    And an open send request from "Tbilisi" to "Istanbul" by "2026-12-20" for "Electronics" weighing 2 kg
    When the matching engine runs
    Then the trip does not match the send request

  Scenario: Parcel heavier than trip capacity produces no match
    Given an active trip from "Tbilisi" to "Istanbul" on "2026-12-15" accepting "Documents" up to 5 kg
    And an open send request from "Tbilisi" to "Istanbul" by "2026-12-20" for "Documents" weighing 6 kg
    When the matching engine runs
    Then the trip does not match the send request

  Scenario: Occupied trip produces no match
    Given an occupied trip from "Tbilisi" to "Istanbul" on "2026-12-15" accepting "Documents" up to 5 kg
    And an open send request from "Tbilisi" to "Istanbul" by "2026-12-20" for "Documents" weighing 2 kg
    When the matching engine runs
    Then the trip does not match the send request

  Scenario: Closed send request produces no match
    Given an active trip from "Tbilisi" to "Istanbul" on "2026-12-15" accepting "Documents" up to 5 kg
    And a closed send request from "Tbilisi" to "Istanbul" by "2026-12-20" for "Documents" weighing 2 kg
    When the matching engine runs
    Then the trip does not match the send request
