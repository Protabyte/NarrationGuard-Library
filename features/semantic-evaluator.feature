Feature: An optional second opinion
  A host may supply a semantic evaluator. It runs after the fixed rules, it can only add a refusal, and its result is reported as a judgment.

  @NG-R027 @NG-R028 @case:NG-68
  Scenario: Evaluator cannot override a deterministic refusal
    Given the original "The score is withheld."
    And a semantic evaluator that answers that the meaning is kept
    When the rewording "The score is not withheld." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed"
    And the semantic status is "not-run"
    And the evaluator was called 0 times

  @NG-R027 @NG-R028 @case:NG-69
  Scenario: Evaluator refusal stands
    Given the original "The gate is locked."
    And a semantic evaluator that answers that the meaning changed
    When the rewording "The gate is locked." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "evaluator-refused"
    And the semantic status is "refused"
    And the evaluator was called 1 times

  @NG-R029 @case:NG-70
  Scenario: Evaluator failure refuses
    Given the original "The gate is locked."
    And a semantic evaluator that fails with an error
    When the rewording "The gate is locked." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "evaluator-unavailable"
    And the semantic status is "unavailable"
    And the evaluator was called 1 times

  @NG-R029 @case:NG-71
  Scenario: Evaluator says it cannot judge
    Given the original "The gate is locked."
    And a semantic evaluator that answers that it cannot judge
    When the rewording "The gate is locked." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "evaluator-unavailable"
    And the semantic status is "unavailable"
    And the evaluator was called 1 times

  @NG-R027 @NG-R030 @case:NG-72
  Scenario: Evaluator agrees and is reported separately
    Given the original "The gate is locked."
    And a semantic evaluator that answers that the meaning is kept
    When the rewording "The gate is locked." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the semantic status is "passed"
    And the evaluator was called 1 times
