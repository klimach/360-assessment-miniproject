import { FormControl, FormGroup } from '@angular/forms';
import { formErrorMessages } from './form-errors';

describe('formErrorMessages', () => {
  const form = () => new FormGroup({ managerId: new FormControl<number | null>(null) });

  it('puts field errors on matching controls', () => {
    const group = form();
    const messages = formErrorMessages(
      group,
      { status: 400, detail: null, fieldErrors: { managerid: ['Cycle'], other: ['Other'] } },
      () => 'generic',
    );

    expect(group.controls.managerId.errors?.['server']).toBe('Cycle');
    expect(messages).toEqual(['Other']);
  });

  it('describes errors without field details', () => {
    expect(
      formErrorMessages(form(), { status: 409, detail: 'Busy', fieldErrors: {} }, (e) => e.detail!),
    ).toEqual(['Busy']);
  });
});
