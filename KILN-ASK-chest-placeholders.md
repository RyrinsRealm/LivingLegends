Draft for an issue on frostdev-ops/kiln. Waits for Marshall's OK on a card before it posts. No mod names in the post.

---

**Title:** Disabled-mod items in chests and placed props are lost on a self-hosted world (Kiln 0.2.0-dev.33.19)

**Body:**

Turning a mod off on a self-hosted world loses its items in chests and its placed props. Backpack stacks come through fine as `[Missing: ...]`.

The 0.2.0-dev.32.36 notes said chests on self-hosted worlds still needed a follow-up after the backpack fix. Is it still on the list? This is what it looks like on 33.19.

Setup: a solo world on Kiln 0.2.0-dev.33.19, plus a small test mod that registers one material (an `ItemDefinition` copying `Material_T1_Twigs`, with its own icon) and one bed (a `Blocks.Define` bed, item clone of `Prop_Decoration_Comfort1_T0_Bed_Cot`).

1. Give 4 of the material. Put 2 in a plain chest inside the base and keep 2 in the backpack. Place the bed inside the base.
2. Save, quit, start again. All 4 stacks and the bed are there, and nothing in kiln.log says otherwise.
3. Turn the test mod off in the launcher, start, open the world. kiln.log has `missing content: 4 item(s) of mods that are not loaded are kept as placeholders (their saved stacks stay)`.
   - Backpack: 2 placeholders, with the description naming the mod. Good.
   - Chest: the slot is empty.
   - Bed: no longer in the base. An item of it is on the action bar.
4. Turn the mod back on, start, open the world. The backpack's 2 come back with their name and icon. The chest is still empty, so those 2 are gone for good. The bed stays an item on the action bar and isn't placed again.

Nothing in kiln.log mentions the chest stack or the bed going away.

What we'd hope for: a chest's stacks of a disabled mod's items survive as placeholders the way backpack stacks do, and a placed prop of a disabled mod comes back when the mod does (or at least ends up in a chest or bag, not dropped). A log line when a world drops a stack it can't resolve would help too.

Logs from both starts can be attached if useful.
