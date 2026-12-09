extends Node
## Global event bus (autoload "GameEvents").
## Phase 4 ka WantedManager inhi signals ko sun kar wanted level badhayega.

signal any_damaged(health: Node, amount: float, source: Node)
signal any_died(health: Node, source: Node)
signal prop_destroyed(prop: Node, source: Node)
signal toast(text: String)
