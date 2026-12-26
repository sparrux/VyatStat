/**
 * How an action of a card has ended. Without a `failure` it may be not done too: the user has changed their mind, or
 * there is no connection and the message about it is over the page.
 */
export interface ActionResult {
  readonly done: boolean;
  /** Why the server has refused. */
  readonly failure: string | null;
}
