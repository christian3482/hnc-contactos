import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { api, ApiError } from '../api.js';

const MAX_FOTO = 2 * 1024 * 1024;
const MAX_MEDIOS = 5;

function Errores({ lista }) {
  return lista?.length ? <span className="field-error">{lista.join(' ')}</span> : null;
}

function Multi({ label, valores, setValores, type, placeholder, maxLength, errores }) {
  const cambiar = (i, v) => setValores(valores.map((x, j) => (j === i ? v : x)));
  const quitar = (i) => setValores(valores.length > 1 ? valores.filter((_, j) => j !== i) : ['']);
  return (
    <div className="field">
      <label>{label}</label>
      <div className="multi-list">
        {valores.map((v, i) => (
          <div className="multi-row" key={i}>
            <input type={type} className="input" value={v} maxLength={maxLength} placeholder={placeholder}
                   onChange={(e) => cambiar(i, e.target.value)} />
            <button type="button" className="btn btn-outline btn-sm" onClick={() => quitar(i)}>Quitar</button>
          </div>
        ))}
      </div>
      {valores.length < MAX_MEDIOS && (
        <button type="button" className="btn btn-link" onClick={() => setValores([...valores, ''])}>+ Agregar</button>
      )}
      <Errores lista={errores} />
    </div>
  );
}

export default function Formulario() {
  const { id } = useParams();
  const editando = Boolean(id);
  const navigate = useNavigate();

  const [nombres, setNombres] = useState('');
  const [apellidos, setApellidos] = useState('');
  const [dni, setDni] = useState('');
  const [telefonos, setTelefonos] = useState(['']);
  const [correos, setCorreos] = useState(['']);
  const [foto, setFoto] = useState(null);
  const [fotoActual, setFotoActual] = useState(null);
  const [errores, setErrores] = useState({});
  const [cargando, setCargando] = useState(editando);
  const [guardando, setGuardando] = useState(false);

  useEffect(() => {
    if (!editando) return;
    api.get(`/api/contactos/${id}`)
      .then((c) => {
        setNombres(c.nombres); setApellidos(c.apellidos); setDni(c.dni);
        setTelefonos(c.telefonos.length ? c.telefonos : ['']);
        setCorreos(c.correos.length ? c.correos : ['']);
        setFotoActual(c.fotoUrl);
      })
      .catch((e) => setErrores({ '': [e.status === 404 ? 'Contacto no encontrado.' : e.message] }))
      .finally(() => setCargando(false));
  }, [id, editando]);

  function onFoto(e) {
    const f = e.target.files?.[0] ?? null;
    setErrores((p) => ({ ...p, foto: undefined }));
    if (f && f.size > MAX_FOTO) { setErrores((p) => ({ ...p, foto: ['La foto supera los 2 MB.'] })); e.target.value = ''; return; }
    if (f && !['image/jpeg', 'image/png'].includes(f.type)) { setErrores((p) => ({ ...p, foto: ['Solo se aceptan imágenes JPG o PNG.'] })); e.target.value = ''; return; }
    setFoto(f);
  }

  async function onSubmit(e) {
    e.preventDefault();
    setErrores({});
    setGuardando(true);
    // multipart/form-data porque lleva la foto. El servidor vuelve a validar todo.
    const fd = new FormData();
    fd.append('Nombres', nombres);
    fd.append('Apellidos', apellidos);
    fd.append('Dni', dni);
    telefonos.filter((t) => t.trim()).forEach((t) => fd.append('Telefonos', t));
    correos.filter((m) => m.trim()).forEach((m) => fd.append('Correos', m));
    if (foto) fd.append('Foto', foto);

    try {
      const guardado = editando ? await api.put(`/api/contactos/${id}`, fd) : await api.post('/api/contactos', fd);
      navigate(`/contactos/${guardado.id}`, { state: { ok: editando ? 'Contacto actualizado.' : 'Contacto creado.' } });
    } catch (err) {
      if (err instanceof ApiError && Object.keys(err.errors).length) setErrores(err.errors);
      else setErrores({ '': [err.message] });
    } finally {
      setGuardando(false);
    }
  }

  if (cargando) return <p className="muted">Cargando…</p>;

  return (
    <>
      <h1>{editando ? 'Editar contacto' : 'Nuevo contacto'}</h1>
      <form className="card" onSubmit={onSubmit} noValidate>
        {errores['']?.length > 0 && <div className="alert alert-error" role="alert">{errores[''].join(' ')}</div>}

        <div className="grid-2">
          <div className="field">
            <label htmlFor="nombres">Nombres</label>
            <input id="nombres" className="input" maxLength={80} value={nombres} onChange={(e) => setNombres(e.target.value)} />
            <Errores lista={errores.nombres} />
          </div>
          <div className="field">
            <label htmlFor="apellidos">Apellidos</label>
            <input id="apellidos" className="input" maxLength={80} value={apellidos} onChange={(e) => setApellidos(e.target.value)} />
            <Errores lista={errores.apellidos} />
          </div>
        </div>

        <div className="field">
          <label htmlFor="dni">DNI</label>
          <input id="dni" className="input input-short" maxLength={8} inputMode="numeric" autoComplete="off"
                 value={dni} onChange={(e) => setDni(e.target.value.replace(/\D/g, ''))} />
          <Errores lista={errores.dni} />
        </div>

        <Multi label="Teléfonos" valores={telefonos} setValores={setTelefonos} type="text" maxLength={25}
               placeholder="987 654 321 o 01 456 7890" errores={errores.telefonos} />
        <Multi label="Correos" valores={correos} setValores={setCorreos} type="email" maxLength={254}
               placeholder="nombre@dominio.com" errores={errores.correos} />

        <div className="field">
          <label htmlFor="foto">Foto {editando && '(opcional: déjala vacía para conservar la actual)'}</label>
          {editando && fotoActual && <img className="photo photo-sm" src={fotoActual} alt="Foto actual" />}
          <input id="foto" type="file" className="input" accept="image/jpeg,image/png" onChange={onFoto} />
          <span className="hint">JPG o PNG, máximo 2 MB.</span>
          <Errores lista={errores.foto} />
        </div>

        <div className="actions">
          <button type="submit" className="btn btn-primary" disabled={guardando}>{guardando ? 'Guardando…' : 'Guardar'}</button>
          <Link className="btn btn-outline" to={editando ? `/contactos/${id}` : '/'}>Cancelar</Link>
        </div>
      </form>
    </>
  );
}
