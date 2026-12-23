# RiceShrinkPanel

A row of buttons as wide as their text, like a tool bar. When the window is narrow, the widest buttons give way first:
their text is cut with an ellipsis and its whole text shows in a tool tip, so the row never runs off the edge.

```xml
<rice:RiceShrinkPanel Spacing="4" MinItemWidth="48">
  <Button Content="Run" />
  <Button Content="Rebuild Solution" />
  <Button Content="Clean output" ToolTip.Tip="Deletes bin and obj" />
  <Button rice:RiceShrinkPanel.KeepsWidth="True">
    <mi:MaterialIcon Kind="Refresh" />
  </Button>
</rice:RiceShrinkPanel>
```

| Property | Default | Description |
|----------|---------|-------------|
| `Spacing` | `4` | Room between the children. |
| `MinItemWidth` | `48` | The narrowest a child gets while giving way (unless it wants less). |
| `KeepsWidth` (attached) | `false` | The child never gives way (icon buttons, a search box). |
| `IsShrunk` (attached, read) | `false` | The child is narrower than it wants now: its text is cut. |

- **Fitting**: as long as the children fit they get their own width. Otherwise one cap holds the shrinking ones: the
  widest lose first, narrow ones keep their width as long as they are under the cap.
- **Cut text**: Rice's styles set `TextTrimming="CharacterEllipsis"` on the content of the `Button`s and `ToggleButton`s
  and on the `TextBlock`s directly in the panel. A child whose content is a plain text gets it as a tool tip while it is
  cut; a tool tip of its own is kept, and the given one is taken back when there is room again.
