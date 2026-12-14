import { useState } from "react";
import { getErrorMessage, getFieldErrors } from "../api/errors";

type FormValues<F extends string> = Record<F, string>;
type FormErrors<F extends string> = Partial<Record<F, string>>;

interface AuthFormOptions<F extends string> {
  initialValues: FormValues<F>;
  validate: (values: FormValues<F>) => FormErrors<F>;
  submitValues: (values: FormValues<F>) => Promise<void>;
}

export function useAuthForm<F extends string>({
  initialValues,
  validate,
  submitValues,
}: AuthFormOptions<F>) {
  const [values, setValues] = useState(initialValues);
  const [fieldErrors, setFieldErrors] = useState<FormErrors<F>>({});
  const [formError, setFormError] = useState<string>();
  const [isSubmitting, setIsSubmitting] = useState(false);

  const setField = (field: F, value: string) => {
    setValues((current) => ({ ...current, [field]: value }));
    setFieldErrors((current) => ({ ...current, [field]: undefined }));
  };

  const bind = (field: F) => ({
    value: values[field],
    error: fieldErrors[field],
    editable: !isSubmitting,
    onChangeText: (value: string) => setField(field, value),
  });

  const submit = async () => {
    const errors = validate(values);
    setFieldErrors(errors);
    setFormError(undefined);
    if (Object.values(errors).some(Boolean)) {
      return;
    }

    setIsSubmitting(true);
    try {
      await submitValues(values);
    } catch (error) {
      setFormError(getErrorMessage(error));
      setFieldErrors(getFieldErrors(error) as FormErrors<F>);
    } finally {
      setIsSubmitting(false);
    }
  };

  return { formError, isSubmitting, bind, submit };
}
