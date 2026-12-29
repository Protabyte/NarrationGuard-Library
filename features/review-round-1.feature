# Proposed scenarios, contract 0.2-draft. Synthetic data. Not reviewed.
Feature: Declared replacements and currency codes

  @NG-R035 @case:NG-82
  Scenario: A pair may not hold words of direction
    Given the sentence "Attendance increased 12%."
    And the caller allows "rose" in place of "increased"
    When it is reworded as "Attendance rose 12%."
    Then the verdict is "refused"
    And the reasons are, in this order, "configuration-invalid"

  @NG-R008 @case:NG-83
  Scenario: A currency code changes
    Given the sentence "The fee is 500 USD."
    When it is reworded as "The fee is 500 EUR."
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the original sentence is kept
