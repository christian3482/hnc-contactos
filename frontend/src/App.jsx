import { Link, Navigate, Outlet, Route, Routes, useLocation } from 'react-router-dom';
import { useAuth } from './auth.jsx';
import Login from './pages/Login.jsx';
import Lista from './pages/Lista.jsx';
import Detalle from './pages/Detalle.jsx';
import Formulario from './pages/Formulario.jsx';

function Layout() {
  const { user, logout } = useAuth();
  return (
    <>
      <header className="topbar">
        <Link className="brand" to="/">Contactos HNC</Link>
        <nav className="topbar-right">
          <span className="user">{user.email}</span>
          <button className="btn btn-outline btn-sm" onClick={logout}>Cerrar sesión</button>
        </nav>
      </header>
      <main className="container"><Outlet /></main>
    </>
  );
}

// Protege las pantallas: sin sesión, al login (el servidor igual protege la API).
function RequireAuth() {
  const { user, loading } = useAuth();
  const location = useLocation();
  if (loading) return <main className="container"><p className="muted">Cargando…</p></main>;
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  return <Layout />;
}

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route element={<RequireAuth />}>
        <Route path="/" element={<Lista />} />
        <Route path="/contactos/nuevo" element={<Formulario />} />
        <Route path="/contactos/:id" element={<Detalle />} />
        <Route path="/contactos/:id/editar" element={<Formulario />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}
