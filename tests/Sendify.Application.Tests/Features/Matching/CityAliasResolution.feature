Feature: City name alias resolution

  Scenario: Baku matches Bakı through the alias catalogue
    Given the city alias catalogue is loaded
    When the cities "Baku" and "Bakı" are resolved
    Then both cities resolve to "Bakı"

  Scenario: Cyrillic Баку matches Bakı through the alias catalogue
    Given the city alias catalogue is loaded
    When the cities "Баку" and "Bakı" are resolved
    Then both cities resolve to "Bakı"

  Scenario: Ganja matches Gəncə through the alias catalogue
    Given the city alias catalogue is loaded
    When the cities "Ganja" and "Gəncə" are resolved
    Then both cities resolve to "Gəncə"

  Scenario: Unknown city falls back to an exact normalised match
    Given the city alias catalogue is loaded
    When the cities "  tbilisi " and "Tbilisi" are resolved
    Then both cities resolve to "Tbilisi"

  Scenario: Azerbaijani culture treats dotted and dotless I as the same city
    Given the city alias catalogue is loaded
    When the cities "BAKI" and "bakı" are resolved
    Then both cities resolve to "Bakı"
