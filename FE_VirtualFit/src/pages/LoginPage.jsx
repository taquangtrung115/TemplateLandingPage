import { Link, Navigate, useLocation } from 'react-router-dom';
import { useAuth } from '../contexts/AuthContext';
import useAction from '../hooks/useAction';
import { ErrorNotice, Field, PageHeader } from '../components/Common';
import { paths } from '../routes/paths';

export default function LoginPage() {
  const auth = useAuth();
  const action = useAction();
  const { state } = useLocation();
  const returnPath = /^\/admin(?:\/|\?|$)/.test(state?.from || '') ? state.from : paths.admin;
  if (auth.token) return <Navigate to={returnPath} replace />;
  return <main className="page narrow"><PageHeader title="Đăng nhập quản trị" />
    <form className="surface stack" onSubmit={event => {
      event.preventDefault();
      const fields = new FormData(event.currentTarget);
      void action.run(() => auth.login({ email: fields.get('email'), password: fields.get('password') }));
    }}>
      <Field label="Email"><input name="email" type="email" autoComplete="username" required /></Field>
      <Field label="Mật khẩu"><input name="password" type="password" autoComplete="current-password" required /></Field>
      <ErrorNotice message={action.error} />
      <div className="button-row"><button className="button primary" disabled={action.busy}>Đăng nhập</button><Link to={paths.home}>Về Studio</Link></div>
    </form>
  </main>;
}
