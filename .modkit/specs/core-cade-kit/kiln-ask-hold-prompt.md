# Draft for Kiln: a held prompt (not sent)

For Marshall to send or not. Nothing has been sent.

---

**A hold option for Offers**

Living Legends puts a "Pack up" prompt on a camp's tent with `Offers.TryAdd`. Players expect it to work like the
game's own Pick up, which you hold E for, but an offer is a tap: one press packs the camp up at once. On a dedicated
server (0.2.0-dev.33.40) we also saw that outside a base only our prompt shows on the tent, not the game's Pick up, so
the tap is the only way there.

`OfferOptions` has `Sequence`, `RangeMeters`, `LowPriority`, `BuildMode`, `Reach` and `From`, and we couldn't find a
hold in `modding/offers.md`. Could an offer take a hold time, so E has to be held (with the game's own fill ring, if it
can be drawn) before the callback runs? Something like `OfferOptions.HoldSeconds`.

Two smaller questions while we're here:
- Is there a reason the game's Pick up doesn't show on a prop placed with `Build.PlaceProp` outside a base, when it
  does inside one?
- Does a prop in god mode (`Combat.SetInvulnerable`) still take the game's Pick up and `Build.RemoveProp`?

Thanks for Kiln.
