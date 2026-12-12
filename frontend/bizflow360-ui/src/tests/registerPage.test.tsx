import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider } from '../context/AuthContext';
import { RegisterPage } from '../pages/RegisterPage';
import { authService } from '../api/services/authService';

const renderRegister = () => {
  return render(
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <MemoryRouter initialEntries={['/register']}>
            <Routes>
              <Route path="/register" element={<RegisterPage />} />
              <Route path="/login" element={<div>Login Page</div>} />
            </Routes>
          </MemoryRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );
};

describe('RegisterPage Redesign (Phase 8.2)', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('renders branding headline, form fields, and Sign in link to /login', () => {
    renderRegister();

    expect(screen.getByText('BizFlow360')).toBeInTheDocument();
    expect(screen.getByText('Start Managing Your Business Smarter.')).toBeInTheDocument();
    expect(screen.getByText('Create your account')).toBeInTheDocument();

    expect(screen.getByLabelText(/First Name/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/Last Name/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/Email Address/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/^Password/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/Confirm Password/i)).toBeInTheDocument();

    const signInLink = screen.getByRole('link', { name: /Sign in/i });
    expect(signInLink).toHaveAttribute('href', '/login');
  });

  it('validates required fields and email format before calling API', async () => {
    const registerSpy = vi.spyOn(authService, 'register');
    renderRegister();

    fireEvent.click(screen.getByRole('button', { name: /Create Account/i }));
    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent('Please fill in all required fields.');
    });

    fireEvent.change(screen.getByLabelText(/First Name/i), { target: { value: 'Alex' } });
    fireEvent.change(screen.getByLabelText(/Last Name/i), { target: { value: 'Zero' } });
    fireEvent.change(screen.getByLabelText(/Email Address/i), { target: { value: 'invalid-email' } });
    fireEvent.change(screen.getByLabelText(/^Password/i), { target: { value: 'Password123!' } });
    fireEvent.change(screen.getByLabelText(/Confirm Password/i), { target: { value: 'Password123!' } });

    fireEvent.click(screen.getByRole('button', { name: /Create Account/i }));
    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent('Please enter a valid email address.');
    });

    expect(registerSpy).not.toHaveBeenCalled();
  });

  it('validates password minimum length (8 chars) and password mismatch', async () => {
    const registerSpy = vi.spyOn(authService, 'register');
    renderRegister();

    fireEvent.change(screen.getByLabelText(/First Name/i), { target: { value: 'Alex' } });
    fireEvent.change(screen.getByLabelText(/Last Name/i), { target: { value: 'Zero' } });
    fireEvent.change(screen.getByLabelText(/Email Address/i), { target: { value: 'alex@bizflow360.com' } });
    fireEvent.change(screen.getByLabelText(/^Password/i), { target: { value: 'Short1!' } });
    fireEvent.change(screen.getByLabelText(/Confirm Password/i), { target: { value: 'Short1!' } });

    fireEvent.click(screen.getByRole('button', { name: /Create Account/i }));
    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent('Password must be at least 8 characters in length.');
    });

    // Lowercase-only 8-char password should show uppercase/lowercase/number requirement alert
    fireEvent.change(screen.getByLabelText(/^Password/i), { target: { value: 'abcdefgh' } });
    fireEvent.change(screen.getByLabelText(/Confirm Password/i), { target: { value: 'abcdefgh' } });
    fireEvent.click(screen.getByRole('button', { name: /Create Account/i }));
    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent(/include at least one uppercase letter/i);
    });

    fireEvent.change(screen.getByLabelText(/^Password/i), { target: { value: 'ValidPass123!' } });
    fireEvent.change(screen.getByLabelText(/Confirm Password/i), { target: { value: 'Different123!' } });

    fireEvent.click(screen.getByRole('button', { name: /Create Account/i }));
    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent('Passwords do not match.');
    });

    expect(registerSpy).not.toHaveBeenCalled();
  });

  it('toggles visibility independently for Password and Confirm Password', () => {
    renderRegister();

    const passwordInput = screen.getByLabelText(/^Password/i) as HTMLInputElement;
    const confirmInput = screen.getByLabelText(/Confirm Password/i) as HTMLInputElement;

    expect(passwordInput.type).toBe('password');
    expect(confirmInput.type).toBe('password');

    fireEvent.click(screen.getByRole('button', { name: 'Show password' }));
    expect(passwordInput.type).toBe('text');
    expect(confirmInput.type).toBe('password');

    fireEvent.click(screen.getByRole('button', { name: 'Show password confirmation' }));
    expect(confirmInput.type).toBe('text');
  });

  it('prevents duplicate submissions, displays API errors, and navigates to /login after success', async () => {
    const apiFailSpy = vi.spyOn(authService, 'register').mockRejectedValueOnce(new Error('Email is already registered.'));

    renderRegister();

    fireEvent.change(screen.getByLabelText(/First Name/i), { target: { value: 'Jane' } });
    fireEvent.change(screen.getByLabelText(/Last Name/i), { target: { value: 'Doe' } });
    fireEvent.change(screen.getByLabelText(/Email Address/i), { target: { value: 'jane@bizflow360.com' } });
    fireEvent.change(screen.getByLabelText(/^Password/i), { target: { value: 'SecurePass123!' } });
    fireEvent.change(screen.getByLabelText(/Confirm Password/i), { target: { value: 'SecurePass123!' } });

    fireEvent.click(screen.getByRole('button', { name: /Create Account/i }));

    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent('Email is already registered.');
    });
    expect(apiFailSpy).toHaveBeenCalledTimes(1);
    apiFailSpy.mockClear();

    let resolveReg!: (val: Awaited<ReturnType<typeof authService.register>>) => void;
    const successSpy = vi.spyOn(authService, 'register').mockImplementationOnce(
      () =>
        new Promise((resolve) => {
          resolveReg = resolve;
        })
    );

    const submitBtn = screen.getByRole('button', { name: /Create Account/i });
    fireEvent.click(submitBtn);
    fireEvent.click(submitBtn);

    expect(successSpy).toHaveBeenCalledTimes(1);
    expect(submitBtn).toBeDisabled();

    resolveReg({
      success: true,
      data: { userId: 'u-1', email: 'jane@bizflow360.com', fullName: 'Jane Doe', message: 'Registered' },
      message: 'Registered',
      errors: null,
    });

    await waitFor(() => {
      expect(screen.getByText('Account Created Successfully!')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Go to Sign In/i }));
    await waitFor(() => {
      expect(screen.getByText('Login Page')).toBeInTheDocument();
    });

    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);
  });
});
