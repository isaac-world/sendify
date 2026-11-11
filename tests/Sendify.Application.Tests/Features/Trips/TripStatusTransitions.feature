Feature: Trip status transitions

  Scenario: Active trip can be marked occupied
    Given a traveler has an active trip
    When the traveler marks the trip occupied
    Then the trip status is "Occupied"

  Scenario: Occupied trip can be reactivated
    Given a traveler has an occupied trip
    When the traveler reactivates the trip
    Then the trip status is "Active"

  Scenario: Active trip can be cancelled
    Given a traveler has an active trip
    When the traveler cancels the trip
    Then the trip status is "Cancelled"

  Scenario: Cancelled trip cannot become active
    Given a traveler has a cancelled trip
    When the traveler reactivates the trip
    Then the status change is rejected with code "trip.invalid_status_transition"
    And the trip status is "Cancelled"

  Scenario: Non-owner cannot change trip status
    Given a traveler has an active trip
    When another user marks the trip occupied
    Then the status change is rejected with code "trip.not_owner"
    And the trip status is "Active"
