Feature: Sender initiates contact

  Scenario: Sender contacts a traveler and receives a deeplink
    Given a sender has an open request that matches an active trip offering "WhatsApp"
    When the sender contacts the traveler on "WhatsApp"
    Then a contact event is logged
    And the deeplink is "https://wa.me/994501234567"

  Scenario: Sender without a send request for the trip is forbidden
    Given a sender has an open request that does not match an active trip offering "WhatsApp"
    When the sender contacts the traveler on "WhatsApp"
    Then contact is rejected with status 403

  Scenario: Occupied trip cannot be contacted
    Given a sender has an open request that matches an occupied trip offering "WhatsApp"
    When the sender contacts the traveler on "WhatsApp"
    Then contact is rejected with status 422

  Scenario: Unknown contact channel is rejected
    Given a sender has an open request that matches an active trip offering "WhatsApp"
    When the sender contacts the traveler on "SmokeSignal"
    Then contact is rejected with status 400
