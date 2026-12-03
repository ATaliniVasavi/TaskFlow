import { describe, expect, it } from 'vitest';
import { ToastService, ToastType } from './toast.service';

describe('ToastService', () => {
  it('publishes a typed message and removes it when dismissed', () => {
    const service = new ToastService();

    service.success('Member removed.');
    const message = service.messages()[0];

    expect(message.type).toBe(ToastType.Success);
    expect(message.message).toBe('Member removed.');

    service.dismiss(message.id);
    expect(service.messages()).toEqual([]);
  });
});
