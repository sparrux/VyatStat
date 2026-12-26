/**
 * Whether a click on the target is outside an overlay opened by the trigger. The trigger closes its overlay by itself;
 * a question or a list opened from the overlay is over it, not outside.
 */
export function isOutside(target: Element, trigger: Element): boolean {
  const layer = target.closest('.cdk-overlay-container > *');
  return !trigger.contains(target) && (!layer || layer.contains(trigger));
}

/** Whether a closing overlay should give the focus back: a click outside may have moved it to another control. */
export function ownsFocus(overlay: Element): boolean {
  const focused = document.activeElement;
  return !focused || focused === document.body || overlay.contains(focused);
}
