import type { Recipient } from './summary-api';

/** Own copy of the Gifts labels: features never import each other (web design decisions). */
export const recipientLabels: Record<Recipient, string> = {
  Maria: 'Маша',
  Vitaliy: 'Віталій',
  Together: 'Разом',
};

export const recipientOrder: readonly Recipient[] = [
  'Maria',
  'Vitaliy',
  'Together',
];
