// jsdom has no AnimationEvent, so React would not register onAnimationEnd. Import first, before React.
class AnimationEventStub extends Event implements AnimationEvent {
  readonly animationName: string;
  readonly elapsedTime: number;
  readonly pseudoElement: string;

  constructor(type: string, init: AnimationEventInit = {}) {
    super(type, init);
    this.animationName = init.animationName ?? "";
    this.elapsedTime = init.elapsedTime ?? 0;
    this.pseudoElement = init.pseudoElement ?? "";
  }
}

globalThis.AnimationEvent = AnimationEventStub;
