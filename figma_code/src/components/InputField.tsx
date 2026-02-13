import { ReactNode } from 'react';

interface InputFieldProps {
  label: string;
  placeholder?: string;
  defaultValue?: string;
  type?: string;
  icon?: ReactNode;
}

export function InputField({ label, placeholder, defaultValue, type = 'text', icon }: InputFieldProps) {
  return (
    <div>
      <label className="block text-[10px] font-medium text-slate-700 mb-0.5">{label}</label>
      <div className="relative">
        {icon && (
          <div className="absolute left-2 top-1/2 -translate-y-1/2">
            {icon}
          </div>
        )}
        <input
          type={type}
          placeholder={placeholder}
          defaultValue={defaultValue}
          className={`w-full px-2 py-1 text-xs bg-white border border-slate-200 rounded focus:outline-none focus:ring-1 focus:ring-blue-500 focus:border-transparent transition-all ${
            icon ? 'pl-7' : ''
          }`}
        />
      </div>
    </div>
  );
}